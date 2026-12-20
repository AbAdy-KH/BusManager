using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Api.Common;
using BusManager.Application.Common.DTOs.Calendars;
using BusManager.Application.Common.Time;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ServiceCalendarController : ControllerBase
{
    private readonly IServiceCalendarService _calendarService;

    public ServiceCalendarController(IServiceCalendarService calendarService)
    {
        _calendarService = calendarService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<IEnumerable<ServiceCalendarResponseDto>>> GetAll()
    {
        var calendars = await _calendarService.GetAllCalendars();
        return Ok(calendars);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<ServiceCalendarResponseDto>> GetById(string id)
    {
        var calendar = await _calendarService.GetCalendarById(id);
        if (calendar == null) return NotFound(new { message = "Service calendar not found." });
        return Ok(calendar);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ServiceCalendarResponseDto>> Create([FromBody] ServiceCalendarRequestDto dto)
    {
        var result = await _calendarService.CreateCalendar(dto);
        if (!result.Succeeded)
        {
            return this.ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ServiceCalendarResponseDto>> Update(
        string id,
        [FromBody] ServiceCalendarRequestDto dto)
    {
        var result = await _calendarService.UpdateCalendar(id, dto);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(string id)
    {
        var result = await _calendarService.DeleteCalendar(id);
        return this.ToActionResult(result);
    }

    [HttpPost("{id}/generate")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<GenerateCalendarTripsResponseDto>> GenerateTrips(
        string id,
        [FromQuery] DateTime? date = null)
    {
        var targetDate = date ?? AppTime.TodayLocalDate;
        var result = await _calendarService.GenerateTripsForDateAsync(id, targetDate);
        if (!result.Success)
        {
            return BadRequest(result);
        }
        return Ok(result);
    }
}
