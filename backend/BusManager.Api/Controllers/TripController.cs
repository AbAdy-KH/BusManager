using System.Security.Claims;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Driver")]
    public class TripController : ControllerBase
    {
        private readonly ITripService _tripService;

        public TripController(ITripService tripService)
        {
            _tripService = tripService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<TripListDto>>> GetAll([FromQuery] DateTime? date = null)
        {
            var tripsList = await _tripService.GetTripsList(date);
            return Ok(tripsList);
        }

        [HttpGet("my")]
        [Authorize(Roles = "Driver")]
        public async Task<ActionResult<IEnumerable<TripListDto>>> GetMyTrips([FromQuery] DateTime? date = null)
        {
            var driverId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(driverId))
            {
                return Unauthorized();
            }

            var trips = await _tripService.GetMyTripsAsync(driverId, date);
            return Ok(trips);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TripDetailDto>> GetById(string id)
        {
            var trip = await _tripService.GetByIdAsync(id);
            if (trip == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && trip.BusDriver?.DriverId != currentUserId)
            {
                return Forbid();
            }

            return Ok(ToDetailDto(trip));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<TripDetailDto>> Create([FromBody] TripDto dto)
        {
            var created = await _tripService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDetailDto(created));
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<TripDetailDto>> Update(string id, [FromBody] TripDto dto)
        {
            var updated = await _tripService.UpdateAsync(id, dto);
            if (updated == null) return NotFound();
            return Ok(ToDetailDto(updated));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string id)
        {
            await _tripService.DeleteAsync(id);
            return NoContent();
        }

        [HttpPost("{id}/start")]
        public async Task<ActionResult> StartTrip(string id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

            var result = await _tripService.StartTripAsync(id, currentUserId, User.IsInRole("Admin"));
            return MapActionResult(result);
        }

        [HttpPost("{id}/cancel-start")]
        public async Task<ActionResult> CancelStartTrip(string id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

            var result = await _tripService.CancelStartTripAsync(id, currentUserId, User.IsInRole("Admin"));
            return MapActionResult(result);
        }

        [HttpPost("{id}/end")]
        public async Task<ActionResult> EndTrip(string id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

            var result = await _tripService.EndTripAsync(id, currentUserId, User.IsInRole("Admin"));
            return MapActionResult(result);
        }

        private ActionResult MapActionResult(TripActionResult result) => result.Status switch
        {
            TripActionStatus.NotFound => NotFound(new { message = result.Message ?? "Trip not found." }),
            TripActionStatus.Forbidden => Forbid(),
            TripActionStatus.InvalidState => BadRequest(new { message = result.Message ?? "Invalid trip state transition." }),
            TripActionStatus.Success => Ok(new
            {
                id = result.Trip!.Id,
                status = result.Trip.Status.ToString(),
                actualStartTime = result.Trip.ActualStartTime,
                actualArrivalTime = result.Trip.ActualArrivalTime
            }),
            _ => BadRequest(new { message = "Unexpected trip action result." })
        };

        private static TripDetailDto ToDetailDto(Trip t) => new(
            t.Id,
            t.BusDriverId,
            t.RouteId,
            t.ServiceCalendarId,
            t.Status.ToString(),
            t.ScheduledStartTime,
            t.ScheduledArrivalTime,
            t.ActualStartTime,
            t.ActualArrivalTime,
            t.Direction.ToString(),
            t.Notes
        );
    }
}
