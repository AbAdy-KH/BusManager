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
        public async Task<ActionResult<IEnumerable<TripListDto>>> GetAll([FromQuery] DateTime? date = null)
        {
            var tripsList = await _tripService.GetTripsList(date);
            return Ok(tripsList);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Trip>> GetById(string id)
        {
            var trip = await _tripService.GetByIdAsync(id);
            if (trip == null) return NotFound();
            return Ok(trip);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Trip>> Create([FromBody] TripDto dto)
        {
            var created = await _tripService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Trip>> Update(string id, [FromBody] TripDto dto)
        {
            var updated = await _tripService.UpdateAsync(id, dto);
            if (updated == null) return NotFound();
            return Ok(updated);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string id)
        {
            await _tripService.DeleteAsync(id);
            return NoContent();
        }

        [HttpPost("{id}/start")]
        public async Task<ActionResult<Trip>> StartTrip(string id)
        {
            var trip = await _tripService.StartTripAsync(id);
            if (trip == null) return NotFound(new { message = "Trip not found." });
            return Ok(trip);
        }

        [HttpPost("{id}/cancel-start")]
        public async Task<ActionResult> CancelStartTrip(string id)
        {
            var trip = await _tripService.CancelStartTripAsync(id);
            if (trip == null) return BadRequest(new { message = "Trip not found or is not currently in progress." });
            return Ok(new { id = trip.Id, status = trip.Status.ToString() });
        }

        [HttpPost("{id}/end")]
        public async Task<ActionResult<Trip>> EndTrip(string id)
        {
            var trip = await _tripService.EndTripAsync(id);
            if (trip == null) return NotFound(new { message = "Trip not found." });
            return Ok(trip);
        }
    }
}
