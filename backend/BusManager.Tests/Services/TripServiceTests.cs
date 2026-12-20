using System;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Trips;
using BusManager.Application.Common.Results;
using BusManager.Application.Common.Time;
using BusManager.Application.Services.Implementations;
using BusManager.Domain.Entities;
using BusManager.Tests.Helpers;

namespace BusManager.Tests.Services
{
    public class TripServiceTests
    {
        [Fact(DisplayName = "TC-T01: Assigned driver can start a Scheduled trip")]
        public async Task StartTripAsync_ByAssignedDriver_SucceedsAndSetsInProgress()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);
            var trip = TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc));

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.StartTripAsync(trip.Id, driver.Id, isAdmin: false);

            // Assert
            Assert.Equal(ServiceResultStatus.Success, result.Status);

            db.ClearTracker();
            var savedTrip = await db.Context.Trips.FindAsync(trip.Id);
            Assert.NotNull(savedTrip);
            Assert.Equal(TripStatus.InProgress, savedTrip.Status);
            Assert.NotNull(savedTrip.ActualStartTime);
            Assert.Equal(DateTimeKind.Utc, savedTrip.ActualStartTime.Value.Kind);
        }

        [Fact(DisplayName = "TC-T02: Different driver trying to start a trip receives Forbidden")]
        public async Task StartTripAsync_ByDifferentDriver_ReturnsForbidden()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var assignedDriver = TestDataBuilder.AddDriver(db, "Assigned Driver");
            var otherDriver = TestDataBuilder.AddDriver(db, "Other Driver");
            var assignment = TestDataBuilder.AddAssignment(db, bus, assignedDriver, DateTime.UtcNow);
            var trip = TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc));

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.StartTripAsync(trip.Id, otherDriver.Id, isAdmin: false);

            // Assert
            Assert.Equal(ServiceResultStatus.Forbidden, result.Status);

            db.ClearTracker();
            var savedTrip = await db.Context.Trips.FindAsync(trip.Id);
            Assert.Equal(TripStatus.Scheduled, savedTrip!.Status);
        }

        [Fact(DisplayName = "TC-T03: Admin can start another driver's Scheduled trip")]
        public async Task StartTripAsync_ByAdmin_Succeeds()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);
            var trip = TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc));

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.StartTripAsync(trip.Id, "admin-user-id", isAdmin: true);

            // Assert
            Assert.Equal(ServiceResultStatus.Success, result.Status);
            Assert.Equal("InProgress", result.Data!.Status);
        }

        [Fact(DisplayName = "TC-T04: Starting a non-existent trip returns NotFound")]
        public async Task StartTripAsync_MissingTrip_ReturnsNotFound()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.StartTripAsync("non-existent-id", "any-user", isAdmin: true);

            // Assert
            Assert.Equal(ServiceResultStatus.NotFound, result.Status);
        }

        [Fact(DisplayName = "TC-T05: Starting a Completed trip returns ValidationError")]
        public async Task StartTripAsync_CompletedTrip_ReturnsInvalidState()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);
            var trip = TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc),
                status: TripStatus.Completed);

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.StartTripAsync(trip.Id, driver.Id, isAdmin: false);

            // Assert
            Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        }

        [Fact(DisplayName = "TC-T06: Driver with an active trip cannot start a second trip")]
        public async Task StartTripAsync_WhenDriverAlreadyHasInProgressTrip_ReturnsInvalidState()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);

            TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc),
                status: TripStatus.InProgress);

            var secondTrip = TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 7, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc),
                status: TripStatus.Scheduled);

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.StartTripAsync(secondTrip.Id, driver.Id, isAdmin: false);

            // Assert
            Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
            Assert.Contains("already has another trip in progress", result.Message);
        }

        [Fact(DisplayName = "TC-T07: Cancel start reverts InProgress trip back to Scheduled")]
        public async Task CancelStartTripAsync_InProgressTrip_RevertsToScheduledAndClearsActualStart()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);
            var trip = TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc),
                status: TripStatus.InProgress);

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.CancelStartTripAsync(trip.Id, driver.Id, isAdmin: false);

            // Assert
            Assert.Equal(ServiceResultStatus.Success, result.Status);

            db.ClearTracker();
            var savedTrip = await db.Context.Trips.FindAsync(trip.Id);
            Assert.Equal(TripStatus.Scheduled, savedTrip!.Status);
            Assert.Null(savedTrip.ActualStartTime);
        }

        [Fact(DisplayName = "TC-T08: Cancelling start on a Scheduled trip returns ValidationError")]
        public async Task CancelStartTripAsync_ScheduledTrip_ReturnsInvalidState()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);
            var trip = TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc),
                status: TripStatus.Scheduled);

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.CancelStartTripAsync(trip.Id, driver.Id, isAdmin: false);

            // Assert
            Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        }

        [Fact(DisplayName = "TC-T09: Ending an InProgress trip marks it Completed and sets ActualArrivalTime")]
        public async Task EndTripAsync_InProgressTrip_SetsCompletedAndArrivalTime()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);
            var trip = TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc),
                status: TripStatus.InProgress);

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.EndTripAsync(trip.Id, driver.Id, isAdmin: false);

            // Assert
            Assert.Equal(ServiceResultStatus.Success, result.Status);

            db.ClearTracker();
            var savedTrip = await db.Context.Trips.FindAsync(trip.Id);
            Assert.Equal(TripStatus.Completed, savedTrip!.Status);
            Assert.NotNull(savedTrip.ActualArrivalTime);
            Assert.Equal(DateTimeKind.Utc, savedTrip.ActualArrivalTime.Value.Kind);
        }

        [Fact(DisplayName = "TC-T10: Ending a Scheduled trip directly returns ValidationError")]
        public async Task EndTripAsync_ScheduledTrip_ReturnsInvalidState()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);
            var trip = TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc),
                status: TripStatus.Scheduled);

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = await service.EndTripAsync(trip.Id, driver.Id, isAdmin: false);

            // Assert
            Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        }

        [Fact(DisplayName = "TC-T11: GetMyTripsAsync returns only that driver's trips for the requested date")]
        public async Task GetMyTripsAsync_FiltersByDriverAndDate()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus1 = TestDataBuilder.AddBus(db, 101, "12-1001");
            var bus2 = TestDataBuilder.AddBus(db, 102, "12-1002");
            var driver1 = TestDataBuilder.AddDriver(db, "Driver One");
            var driver2 = TestDataBuilder.AddDriver(db, "Driver Two");

            var targetDay = new DateTime(2026, 12, 14);
            var assign1Today = TestDataBuilder.AddAssignment(db, bus1, driver1, AppTime.LocalDateAndTimeToUtc(targetDay, new TimeSpan(6, 0, 0)));
            var assign2Today = TestDataBuilder.AddAssignment(db, bus2, driver2, AppTime.LocalDateAndTimeToUtc(targetDay, new TimeSpan(6, 0, 0)));

            // Driver 1's trip on Dec 14 (should be returned)
            var myTodayTrip = TestDataBuilder.AddTrip(
                db,
                assign1Today,
                AppTime.LocalDateAndTimeToUtc(targetDay, new TimeSpan(8, 0, 0)),
                AppTime.LocalDateAndTimeToUtc(targetDay, new TimeSpan(9, 0, 0)));

            // Driver 1's trip on Dec 15 (wrong day)
            TestDataBuilder.AddTrip(
                db,
                assign1Today,
                AppTime.LocalDateAndTimeToUtc(targetDay.AddDays(1), new TimeSpan(8, 0, 0)),
                AppTime.LocalDateAndTimeToUtc(targetDay.AddDays(1), new TimeSpan(9, 0, 0)));

            // Driver 2's trip on Dec 14 (wrong driver)
            TestDataBuilder.AddTrip(
                db,
                assign2Today,
                AppTime.LocalDateAndTimeToUtc(targetDay, new TimeSpan(8, 0, 0)),
                AppTime.LocalDateAndTimeToUtc(targetDay, new TimeSpan(9, 0, 0)));

            var service = new TripService(db.UnitOfWork);

            // Act
            var result = (await service.GetMyTripsAsync(driver1.Id, targetDay)).ToList();

            // Assert
            Assert.Single(result);
            Assert.Equal(myTodayTrip.Id, result[0].TripId);
        }

        [Fact(DisplayName = "TC-T12: Midnight case - trip at 00:30 Jordan time (21:30Z prev day) appears on Jordan date")]
        public async Task GetTripsList_TripJustAfterJordanMidnight_MatchesJordanDate()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, new DateTime(2026, 12, 13, 21, 0, 0, DateTimeKind.Utc));

            // 00:30 AM on Dec 14 in Jordan = 21:30 UTC on Dec 13
            var startUtc = new DateTime(2026, 12, 13, 21, 30, 0, DateTimeKind.Utc);
            var arrivalUtc = new DateTime(2026, 12, 13, 22, 30, 0, DateTimeKind.Utc);
            var midnightTrip = TestDataBuilder.AddTrip(db, assignment, startUtc, arrivalUtc);

            var service = new TripService(db.UnitOfWork);

            // Act
            var dec14Trips = (await service.GetTripsList(new DateTime(2026, 12, 14))).ToList();
            var dec13Trips = (await service.GetTripsList(new DateTime(2026, 12, 13))).ToList();

            // Assert
            Assert.Single(dec14Trips);
            Assert.Equal(midnightTrip.Id, dec14Trips[0].TripId);
            Assert.Empty(dec13Trips);
        }

        [Fact(DisplayName = "TC-T13: CreateAsync converts Unspecified local times (08:00 Jordan) to UTC (05:00Z)")]
        public async Task CreateAsync_WithUnspecifiedLocalTime_SavesAsUtc()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);

            var localStart = new DateTime(2026, 12, 14, 8, 0, 0, DateTimeKind.Unspecified);
            var localArrival = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Unspecified);
            var dto = new TripRequestDto
            {
                BusDriverId = assignment.Id,
                RouteId = null,
                ScheduledStartTime = localStart,
                ScheduledArrivalTime = localArrival,
                Direction = TripDirection.Outbound,
                Notes = "Morning"
            };

            var service = new TripService(db.UnitOfWork);

            // Act
            var created = await service.CreateAsync(dto);

            // Assert
            db.ClearTracker();
            var saved = await db.Context.Trips.FindAsync(created.Id);
            Assert.NotNull(saved);
            Assert.Equal(new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc), saved.ScheduledStartTime);
            Assert.Equal(new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc), saved.ScheduledArrivalTime);
        }
    }
}
