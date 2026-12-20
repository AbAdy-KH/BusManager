using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Routes;
using BusManager.Application.Common.Results;
using BusManager.Application.Services.Implementations;
using BusManager.Domain.Entities;
using BusManager.Tests.Helpers;

namespace BusManager.Tests.Services
{
    public class RouteAndStopProtectionTests
    {
        [Fact(DisplayName = "TC-RS01: UpdateRoute rejects changing code to one already used by another route")]
        public async Task UpdateRoute_WithDuplicateCode_ReturnsConflict()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var route1 = TestDataBuilder.AddRoute(db, "North Line", "N-101");
            var route2 = TestDataBuilder.AddRoute(db, "South Line", "S-202");

            var service = new RouteService(db.UnitOfWork);
            var duplicateCodeDto = new RouteRequestDto
            {
                Name = "South Line Updated",
                Code = route1.Code
            };

            // Act
            var result = await service.UpdateRoute(route2.Id, duplicateCodeDto);

            // Assert
            Assert.Equal(ServiceResultStatus.Conflict, result.Status);
        }

        [Fact(DisplayName = "TC-RS02: DeleteStopPoint blocks deleting a stop assigned to a route")]
        public async Task DeleteStopPoint_WhenUsedInRouteStop_ReturnsConflict()
        {
            // Arrange
            using var db = TestDbFactory.Create();
            var route = TestDataBuilder.AddRoute(db, "Campus Loop", "C-100");
            var stop = new StopPoint
            {
                Name = "Engineering Faculty",
                Latitude = 32.540000m,
                Longitude = 35.855000m,
                IsDropPoint = true,
                IsActive = true
            };
            db.Context.StopPoints.Add(stop);
            db.Context.SaveChanges();

            db.Context.RouteStops.Add(new RouteStop
            {
                RouteId = route.Id,
                StopPointId = stop.Id,
                SequenceOrder = 1,
                EstimatedMinutesFromStart = 0
            });
            db.Context.SaveChanges();
            db.ClearTracker();

            var service = new StopPointService(db.UnitOfWork);

            // Act
            var result = await service.DeleteStopPoint(stop.Id);

            // Assert
            Assert.Equal(ServiceResultStatus.Conflict, result.Status);
            Assert.NotNull(await db.Context.StopPoints.FindAsync(stop.Id));
        }
    }
}
