using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using BusManager.Api.Hubs;
using BusManager.Application.Common.DTOs.Attendance;
using BusManager.Application.Common.DTOs.Tracking;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace BusManager.Tests.Hubs
{
    public class TrackingHubTests
    {
        private static ClaimsPrincipal CreateUser(string userId, string role)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Role, role)
            };

            return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        }

        private static TrackingHub CreateHub(
            ClaimsPrincipal user,
            IBusDriverService busDriverService,
            Mock<IClientProxy>? adminGroupProxy = null)
        {
            var contextMock = new Mock<HubCallerContext>();
            contextMock.Setup(c => c.User).Returns(user);
            contextMock.Setup(c => c.ConnectionId).Returns("test-connection-1");

            var clientsMock = new Mock<IHubCallerClients>();
            clientsMock
                .Setup(c => c.Group("Admins"))
                .Returns((adminGroupProxy ?? new Mock<IClientProxy>()).Object);

            return new TrackingHub(busDriverService)
            {
                Context = contextMock.Object,
                Clients = clientsMock.Object
            };
        }

        [Fact(DisplayName = "TC-H01: Non-driver calling SendBusLocation throws HubException")]
        public async Task SendBusLocation_WhenCallerIsAdmin_ThrowsHubException()
        {
            // Arrange
            var busDriverServiceMock = new Mock<IBusDriverService>();
            var hub = CreateHub(CreateUser("admin-1", "Admin"), busDriverServiceMock.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<HubException>(() =>
                hub.SendBusLocation(new DriverLocationRequestDto { Latitude = 32.5556, Longitude = 35.8500 }));

            Assert.Contains("Only drivers", ex.Message);
        }

        [Theory(DisplayName = "TC-H02: Invalid GPS coordinates throw HubException")]
        [InlineData(91, 0)]
        [InlineData(-91, 0)]
        [InlineData(0, 181)]
        [InlineData(0, -181)]
        [InlineData(0, 0)]
        [InlineData(double.NaN, 35.85)]
        public async Task SendBusLocation_WithInvalidCoordinates_ThrowsHubException(double lat, double lng)
        {
            // Arrange
            var busDriverServiceMock = new Mock<IBusDriverService>();
            var hub = CreateHub(CreateUser("driver-1", "Driver"), busDriverServiceMock.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<HubException>(() =>
                hub.SendBusLocation(new DriverLocationRequestDto { Latitude = lat, Longitude = lng }));

            Assert.Contains("Invalid GPS coordinates", ex.Message);
        }

        [Fact(DisplayName = "TC-H03: Driver without today's assignment throws HubException")]
        public async Task SendBusLocation_WhenDriverHasNoAssignmentToday_ThrowsHubException()
        {
            // Arrange
            var busDriverServiceMock = new Mock<IBusDriverService>();
            busDriverServiceMock
                .Setup(s => s.GetTodayAssignmentByDriverId("driver-1"))
                .ReturnsAsync((BusDriverResponseDto?)null);

            var hub = CreateHub(CreateUser("driver-1", "Driver"), busDriverServiceMock.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<HubException>(() =>
                hub.SendBusLocation(new DriverLocationRequestDto { Latitude = 32.5556, Longitude = 35.8500 }));

            Assert.Contains("No bus assigned for today", ex.Message);
        }

        [Fact(DisplayName = "TC-H04: Valid driver broadcasts server-resolved BusId and BusNumber to Admins")]
        public async Task SendBusLocation_ValidDriver_BroadcastsServerResolvedBusInfo()
        {
            // Arrange
            var assignment = new BusDriverResponseDto(
                Id: "assign-1",
                BusId: "bus-guid-101",
                BusNumber: 101,
                PlateNumber: "12-4501",
                DriverId: "driver-1",
                DriverName: "Ahmad Al-Mansoor",
                LicenseNumber: "JOR-1001",
                CreatedAt: DateTime.UtcNow);

            var busDriverServiceMock = new Mock<IBusDriverService>();
            busDriverServiceMock
                .Setup(s => s.GetTodayAssignmentByDriverId("driver-1"))
                .ReturnsAsync(assignment);

            object?[]? capturedArgs = null;
            var adminGroupProxy = new Mock<IClientProxy>();

            // SendAsync(...) is a C# extension method, so Moq intercepts the underlying SendCoreAsync(...) method.
            adminGroupProxy
                .Setup(p => p.SendCoreAsync(
                    "ReceiveBusLocation",
                    It.IsAny<object?[]>(),
                    It.IsAny<CancellationToken>()))
                .Callback<string, object?[], CancellationToken>((_, args, _) => capturedArgs = args)
                .Returns(Task.CompletedTask);

            var hub = CreateHub(CreateUser("driver-1", "Driver"), busDriverServiceMock.Object, adminGroupProxy);

            // Act
            await hub.SendBusLocation(new DriverLocationRequestDto { Latitude = 32.5556, Longitude = 35.8500 });

            // Assert
            Assert.NotNull(capturedArgs);
            Assert.Single(capturedArgs);

            var sentPayload = Assert.IsType<BusLocationResponseDto>(capturedArgs[0]);
            Assert.Equal("bus-guid-101", sentPayload.BusId);
            Assert.Equal(101, sentPayload.BusNumber);
            Assert.Equal("12-4501", sentPayload.PlateNumber);
            Assert.Equal("Ahmad Al-Mansoor", sentPayload.DriverName);
            Assert.Equal(32.5556, sentPayload.Latitude);
            Assert.Equal(35.8500, sentPayload.Longitude);
            Assert.Equal(DateTimeKind.Utc, sentPayload.TimestampUtc.Kind);
        }
    }
}
