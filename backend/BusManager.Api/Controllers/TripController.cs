using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using BusManager.Api.Common;
using BusManager.Application.Common.DTOs.Trips;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers;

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
    public async Task<ActionResult<IEnumerable<TripResponseDto>>> GetAll([FromQuery] DateTime? date = null)
    {
        var tripsList = await _tripService.GetTripsList(date);
        return Ok(tripsList);
    }

    [HttpGet("my")]
    [Authorize(Roles = "Driver")]
    public async Task<ActionResult<IEnumerable<TripResponseDto>>> GetMyTrips([FromQuery] DateTime? date = null)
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
    public async Task<ActionResult<TripDetailResponseDto>> GetById(string id)
    {
        var trip = await _tripService.GetByIdAsync(id);
        if (trip == null) return NotFound(new { message = "Trip not found." });

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!User.IsInRole("Admin") && trip.DriverId != currentUserId)
        {
            return Forbid();
        }

        return Ok(trip);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<TripDetailResponseDto>> Create([FromBody] TripRequestDto dto)
    {
        var created = await _tripService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<TripDetailResponseDto>> Update(string id, [FromBody] TripRequestDto dto)
    {
        var result = await _tripService.UpdateAsync(id, dto);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(string id)
    {
        var result = await _tripService.DeleteAsync(id);
        return result.Succeeded ? NoContent() : this.ToActionResult(result);
    }

    [HttpPost("{id}/start")]
    public async Task<ActionResult<TripDetailResponseDto>> StartTrip(string id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var result = await _tripService.StartTripAsync(id, currentUserId, User.IsInRole("Admin"));
        return this.ToActionResult(result);
    }

    [HttpPost("{id}/cancel-start")]
    public async Task<ActionResult<TripDetailResponseDto>> CancelStartTrip(string id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var result = await _tripService.CancelStartTripAsync(id, currentUserId, User.IsInRole("Admin"));
        return this.ToActionResult(result);
    }

    [HttpPost("{id}/end")]
    public async Task<ActionResult<TripDetailResponseDto>> EndTrip(string id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var result = await _tripService.EndTripAsync(id, currentUserId, User.IsInRole("Admin"));
        return this.ToActionResult(result);
    }
}
