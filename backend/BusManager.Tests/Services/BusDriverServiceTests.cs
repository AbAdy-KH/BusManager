using System;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Attendance;
using BusManager.Application.Common.Time;
using BusManager.Application.Services.Implementations;
using BusManager.Tests.Helpers;

namespace BusManager.Tests.Services
{
    public class BusDriverServiceTests
    {
        [Fact(DisplayName = "TC-B01: Assignment at 00:30 Jordan time today is found by GetTodayAssignmentByDriverId")]
        public async Task GetTodayAssignmentByDriverId_AfterJordanMidnight_ReturnsAssignment()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db, 101, "12-4501");
            var driver = TestDataBuilder.AddDriver(db, "Ahmad");

            // 00:30 AM Jordan time today (in UTC, this timestamp is still on yesterday's date!)
            var jordanMidnightPlus30 = AppTime.LocalDateAndTimeToUtc(
                AppTime.TodayLocalDate,
                new TimeSpan(0, 30, 0));

            TestDataBuilder.AddAssignment(db, bus, driver, jordanMidnightPlus30);

            var service = new BusDriverService(db.UnitOfWork);

            // Act
            var result = await service.GetTodayAssignmentByDriverId(driver.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(bus.Id, result.BusId);
            Assert.Equal(driver.Id, result.DriverId);
        }

        [Fact(DisplayName = "TC-B02: Assignment from yesterday returns null for today's lookup")]
        public async Task GetTodayAssignmentByDriverId_YesterdayAssignment_ReturnsNull()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);

            var yesterdayJordanNoon = AppTime.LocalDateAndTimeToUtc(
                AppTime.TodayLocalDate.AddDays(-1),
                new TimeSpan(12, 0, 0));

            TestDataBuilder.AddAssignment(db, bus, driver, yesterdayJordanNoon);

            var service = new BusDriverService(db.UnitOfWork);

            // Act
            var result = await service.GetTodayAssignmentByDriverId(driver.Id);

            // Assert
            Assert.Null(result);
        }

        [Fact(DisplayName = "TC-B03: Assigning the same driver and bus twice on the same day keeps only one row")]
        public async Task CreateBusDriver_SameDriverAndBusSameDay_DoesNotDuplicate()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);
            var service = new BusDriverService(db.UnitOfWork);

            var firstDto = new BusDriverRequestDto
            {
                BusId = bus.Id,
                DriverId = driver.Id,
                CreatedAt = new DateTime(2026, 12, 14, 3, 0, 0, DateTimeKind.Utc) // 06:00 Jordan
            };
            var secondDto = new BusDriverRequestDto
            {
                BusId = bus.Id,
                DriverId = driver.Id,
                CreatedAt = new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc) // 08:00 Jordan
            };

            // Act
            var firstResult = await service.CreateBusDriver(firstDto);
            var secondResult = await service.CreateBusDriver(secondDto);

            // Assert
            Assert.True(firstResult.Succeeded);
            Assert.True(secondResult.Succeeded);
            Assert.Equal(1, db.Context.BusesDrivers.Count());
        }

        [Fact(DisplayName = "TC-B04: GetAllAssignments returns only assignments for the selected Jordan date")]
        public async Task GetAllAssignments_WithDate_FiltersByOperationalDay()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db);
            var driver = TestDataBuilder.AddDriver(db);

            var dec14 = new DateTime(2026, 12, 14);
            var dec15 = new DateTime(2026, 12, 15);

            var dec14Assignment = TestDataBuilder.AddAssignment(
                db, bus, driver, AppTime.LocalDateAndTimeToUtc(dec14, new TimeSpan(7, 0, 0)));
            TestDataBuilder.AddAssignment(
                db, bus, driver, AppTime.LocalDateAndTimeToUtc(dec15, new TimeSpan(7, 0, 0)));

            var service = new BusDriverService(db.UnitOfWork);

            // Act
            var results = (await service.GetAllAssignments(dec14)).ToList();

            // Assert
            Assert.Single(results);
            Assert.Equal(dec14Assignment.Id, results[0].Id);
        }
    }
}
