using System;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Application.Common.Time;
using BusManager.Application.Services.Implementations;
using BusManager.Tests.Helpers;

namespace BusManager.Tests.Services
{
    public class ServiceCalendarServiceTests
    {
        [Fact(DisplayName = "TC-G01: Non-existent calendar returns Success = false")]
        public async Task GenerateTripsForDateAsync_MissingCalendar_ReturnsFailure()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var service = new ServiceCalendarService(db.UnitOfWork);

            // Act
            var result = await service.GenerateTripsForDateAsync("missing-calendar-id", new DateTime(2026, 12, 14));

            // Assert
            Assert.False(result.Success);
            Assert.Equal(0, result.GeneratedTripsCount);
        }

        [Fact(DisplayName = "TC-G02: Non-operating day (Friday) fails and generates zero trips")]
        public async Task GenerateTripsForDateAsync_NonOperatingDay_ReturnsFailure()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var calendar = TestDataBuilder.AddCalendar(db, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            TestDataBuilder.AddTemplate(db, calendar, bus, driver, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0));

            var service = new ServiceCalendarService(db.UnitOfWork);
            var friday = new DateTime(2026, 12, 18);

            // Act
            var result = await service.GenerateTripsForDateAsync(calendar.Id, friday);

            // Assert
            Assert.False(result.Success);
            Assert.Equal(0, result.GeneratedTripsCount);
            Assert.Equal(0, db.Context.Trips.Count());
        }

        [Fact(DisplayName = "TC-G03: Calendar with no active templates returns Success = false")]
        public async Task GenerateTripsForDateAsync_NoActiveTemplates_ReturnsFailure()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var calendar = TestDataBuilder.AddCalendar(db, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);

            // Add an inactive template only
            TestDataBuilder.AddTemplate(db, calendar, bus, driver, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0), isActive: false);

            var service = new ServiceCalendarService(db.UnitOfWork);
            var monday = new DateTime(2026, 12, 14);

            // Act
            var result = await service.GenerateTripsForDateAsync(calendar.Id, monday);

            // Assert
            Assert.False(result.Success);
            Assert.Equal(0, result.GeneratedTripsCount);
        }

        [Fact(DisplayName = "TC-G04: Valid generation saves trip in UTC and auto-creates assignment at 06:00 Jordan")]
        public async Task GenerateTripsForDateAsync_ValidDay_CreatesTripInUtcAndAutoAssignsBus()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var calendar = TestDataBuilder.AddCalendar(db, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var route = TestDataBuilder.AddRoute(db);

            // Template runs 08:00 -> 09:00 Jordan time
            TestDataBuilder.AddTemplate(db, calendar, bus, driver, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0), route);

            var service = new ServiceCalendarService(db.UnitOfWork);
            var monday = new DateTime(2026, 12, 14);

            // Act
            var result = await service.GenerateTripsForDateAsync(calendar.Id, monday);

            // Assert
            Assert.True(result.Success);
            Assert.Equal(1, result.GeneratedTripsCount);
            Assert.Equal(0, result.SkippedTripsCount);
            Assert.Equal(1, result.CreatedAssignmentsCount);

            db.ClearTracker();
            var savedTrip = db.Context.Trips.Single();
            Assert.Equal(new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc), savedTrip.ScheduledStartTime);
            Assert.Equal(new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc), savedTrip.ScheduledArrivalTime);

            // Auto-created BusDriver assignment is anchored to 06:00 AM Jordan time = 03:00 UTC
            var savedAssignment = db.Context.BusesDrivers.Single();
            Assert.Equal(new DateTime(2026, 12, 14, 3, 0, 0, DateTimeKind.Utc), savedAssignment.CreatedAt);
        }

        [Fact(DisplayName = "TC-G05: Existing assignment on the same day is reused without creating a duplicate")]
        public async Task GenerateTripsForDateAsync_ExistingAssignment_ReusesIt()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var calendar = TestDataBuilder.AddCalendar(db, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var monday = new DateTime(2026, 12, 14);

            var existingAssignment = TestDataBuilder.AddAssignment(
                db, bus, driver, AppTime.LocalDateAndTimeToUtc(monday, new TimeSpan(6, 0, 0)));

            TestDataBuilder.AddTemplate(db, calendar, bus, driver, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0));

            var service = new ServiceCalendarService(db.UnitOfWork);

            // Act
            var result = await service.GenerateTripsForDateAsync(calendar.Id, monday);

            // Assert
            Assert.True(result.Success);
            Assert.Equal(1, result.GeneratedTripsCount);
            Assert.Equal(0, result.CreatedAssignmentsCount);
            Assert.Equal(1, db.Context.BusesDrivers.Count());

            var savedTrip = db.Context.Trips.Single();
            Assert.Equal(existingAssignment.Id, savedTrip.BusDriverId);
        }

        [Fact(DisplayName = "TC-G06: Running generation twice for the same day skips duplicates")]
        public async Task GenerateTripsForDateAsync_CalledTwice_SkipsExistingTrips()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var calendar = TestDataBuilder.AddCalendar(db, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            TestDataBuilder.AddTemplate(db, calendar, bus, driver, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0));

            var service = new ServiceCalendarService(db.UnitOfWork);
            var monday = new DateTime(2026, 12, 14);

            // Act
            var firstRun = await service.GenerateTripsForDateAsync(calendar.Id, monday);
            db.ClearTracker();
            var secondRun = await service.GenerateTripsForDateAsync(calendar.Id, monday);

            // Assert
            Assert.Equal(1, firstRun.GeneratedTripsCount);
            Assert.True(secondRun.Success);
            Assert.Equal(0, secondRun.GeneratedTripsCount);
            Assert.Equal(1, secondRun.SkippedTripsCount);
            Assert.Equal(1, db.Context.Trips.Count());
        }

        [Fact(DisplayName = "TC-G07: Overnight template (23:30 -> 00:30) places arrival on the next day")]
        public async Task GenerateTripsForDateAsync_OvernightArrival_AddsOneDayToArrival()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var calendar = TestDataBuilder.AddCalendar(db, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);

            // Departs 23:30 Jordan on Dec 14, arrives 00:30 Jordan on Dec 15
            TestDataBuilder.AddTemplate(db, calendar, bus, driver, new TimeSpan(23, 30, 0), new TimeSpan(0, 30, 0));

            var service = new ServiceCalendarService(db.UnitOfWork);
            var monday = new DateTime(2026, 12, 14);

            // Act
            var result = await service.GenerateTripsForDateAsync(calendar.Id, monday);

            // Assert
            Assert.True(result.Success);
            var savedTrip = db.Context.Trips.Single();
            Assert.Equal(new DateTime(2026, 12, 14, 20, 30, 0, DateTimeKind.Utc), savedTrip.ScheduledStartTime);
            Assert.Equal(new DateTime(2026, 12, 14, 21, 30, 0, DateTimeKind.Utc), savedTrip.ScheduledArrivalTime);
        }
    }
}
