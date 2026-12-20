using System;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Buses;
using BusManager.Application.Common.Results;
using BusManager.Application.Services.Implementations;
using BusManager.Tests.Helpers;

namespace BusManager.Tests.Services
{
    public class BusServiceTests
    {
        [Fact(DisplayName = "TC-BS01: UpdateBus rejects duplicate bus number or plate number")]
        public async Task UpdateBus_WithDuplicateNumberOrPlate_ReturnsConflict()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus1 = TestDataBuilder.AddBus(db, number: 101, plateNumber: "12-1001");
            var bus2 = TestDataBuilder.AddBus(db, number: 102, plateNumber: "12-1002");

            var service = new BusService(db.UnitOfWork);

            // Try changing bus2's number to 101 (already used by bus1)
            var conflictDto = new BusRequestDto
            {
                Number = bus1.Number,
                PlateNumber = "12-9999",
                Capacity = 45,
                IsActive = true
            };

            // Act
            var result = await service.UpdateBus(bus2.Id, conflictDto);

            // Assert
            Assert.Equal(ServiceResultStatus.Conflict, result.Status);
        }

        [Fact(DisplayName = "TC-BS02: DeleteBus blocks deleting a bus linked to attendance/trips")]
        public async Task DeleteBus_WhenLinkedToAssignment_ReturnsConflictAndPreservesHistory()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db, number: 101, plateNumber: "12-1001");
            var driver = TestDataBuilder.AddDriver(db);
            var assignment = TestDataBuilder.AddAssignment(db, bus, driver, DateTime.UtcNow);
            TestDataBuilder.AddTrip(
                db,
                assignment,
                new DateTime(2026, 12, 14, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc));

            var service = new BusService(db.UnitOfWork);

            // Act
            var result = await service.DeleteBus(bus.Id);

            // Assert
            Assert.Equal(ServiceResultStatus.Conflict, result.Status);
            Assert.NotNull(await db.Context.Buses.FindAsync(bus.Id));
            Assert.Equal(1, db.Context.Trips.Count());
        }

        [Fact(DisplayName = "TC-BS03: DeleteBus succeeds when bus has no linked assignments or templates")]
        public async Task DeleteBus_WhenUnused_Succeeds()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var bus = TestDataBuilder.AddBus(db, number: 199, plateNumber: "12-9999");
            var service = new BusService(db.UnitOfWork);

            // Act
            var result = await service.DeleteBus(bus.Id);

            // Assert
            Assert.Equal(ServiceResultStatus.Success, result.Status);
            db.ClearTracker();
            Assert.Null(await db.Context.Buses.FindAsync(bus.Id));
        }
    }
}
