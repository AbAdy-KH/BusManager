using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using BusManager.Api.Common;
using BusManager.Application.Common.DTOs.Attendance;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BusDriverController : ControllerBase
{
    private readonly IBusDriverService _busDriverService;

    public BusDriverController(IBusDriverService busDriverService)
    {
        _busDriverService = busDriverService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<BusDriverResponseDto>>> GetAll([FromQuery] DateTime? date = null)
    {
        var assignments = await _busDriverService.GetAllAssignments(date);
        return Ok(assignments);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<BusDriverResponseDto>> GetById(string id)
    {
        var assignment = await _busDriverService.GetAssignmentById(id);
        if (assignment == null)
        {
            return NotFound(new { message = "Assignment not found." });
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!User.IsInRole("Admin") && assignment.DriverId != currentUserId)
        {
            return Forbid();
        }

        return Ok(assignment);
    }

    [HttpGet("today/driver/{driverId}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<BusDriverResponseDto>> GetTodayDriverAssignment(string driverId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!User.IsInRole("Admin") && driverId != currentUserId)
        {
            return Forbid();
        }

        var assignment = await _busDriverService.GetTodayAssignmentByDriverId(driverId);
        if (assignment == null)
        {
            return NotFound(new { message = "No bus assigned for this driver today." });
        }

        return Ok(assignment);
    }

    [HttpPost("assign")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Create([FromBody] BusDriverRequestDto busDriverDto)
    {
        var result = await _busDriverService.CreateBusDriver(busDriverDto);
        return this.ToActionResult(result);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<BusDriverResponseDto>> Update(string id, [FromBody] BusDriverRequestDto busDriverDto)
    {
        var result = await _busDriverService.UpdateBusDriver(id, busDriverDto);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(string id)
    {
        var result = await _busDriverService.DeleteBusDriver(id);
        return this.ToActionResult(result);
    }
}
