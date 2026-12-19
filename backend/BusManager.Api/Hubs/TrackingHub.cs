using System;
using System.Security.Claims;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BusManager.Api.Hubs
{
    [Authorize]
    public class TrackingHub : Hub
    {
        private readonly IBusDriverService _busDriverService;

        public TrackingHub(IBusDriverService busDriverService)
        {
            _busDriverService = busDriverService;
        }

        public async Task JoinAdminGroup()
        {
            if (Context.User?.IsInRole("Admin") == true)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
            }
        }

        public async Task SendBusLocation(DriverLocationInputDto location)
        {
            if (Context.User?.IsInRole("Driver") != true)
            {
                throw new HubException("Only drivers can transmit bus locations.");
            }

            if (location == null ||
                double.IsNaN(location.Latitude) || double.IsInfinity(location.Latitude) ||
                double.IsNaN(location.Longitude) || double.IsInfinity(location.Longitude) ||
                location.Latitude < -90 || location.Latitude > 90 ||
                location.Longitude < -180 || location.Longitude > 180 ||
                (location.Latitude == 0 && location.Longitude == 0))
            {
                throw new HubException("Invalid GPS coordinates.");
            }

            var driverId = Context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(driverId))
            {
                throw new HubException("Unauthorized driver identity.");
            }

            var assignment = await _busDriverService.GetTodayAssignmentByDriverId(driverId);
            if (assignment == null)
            {
                throw new HubException("No bus assigned for today.");
            }

            var payload = new BusLocationDto
            {
                BusId = assignment.BusId,
                BusNumber = assignment.BusNumber,
                PlateNumber = assignment.PlateNumber,
                DriverName = assignment.DriverName,
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                TimestampUtc = DateTime.UtcNow
            };

            await Clients.Group("Admins").SendAsync("ReceiveBusLocation", payload);
        }
    }
}
