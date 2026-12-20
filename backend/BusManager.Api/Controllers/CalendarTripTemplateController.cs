using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Api.Common;
using BusManager.Application.Common.DTOs.Calendars;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CalendarTripTemplateController : ControllerBase
{
    private readonly ICalendarTripTemplateService _templateService;

    public CalendarTripTemplateController(ICalendarTripTemplateService templateService)
    {
        _templateService = templateService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<IEnumerable<CalendarTripTemplateResponseDto>>> GetAll(
        [FromQuery] string? calendarId = null)
    {
        var templates = await _templateService.GetTemplates(calendarId);
        return Ok(templates);
    }

    [HttpGet("calendar/{calendarId}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<IEnumerable<CalendarTripTemplateResponseDto>>> GetByCalendar(string calendarId)
    {
        var templates = await _templateService.GetTemplates(calendarId);
        return Ok(templates);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<CalendarTripTemplateResponseDto>> GetById(string id)
    {
        var template = await _templateService.GetTemplateById(id);
        if (template == null) return NotFound(new { message = "Trip template not found." });
        return Ok(template);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Create([FromBody] CalendarTripTemplateRequestDto dto)
    {
        var result = await _templateService.CreateTemplate(dto);
        return result.Succeeded
            ? Ok(new { id = result.Data })
            : this.ToActionResult(result);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Update(string id, [FromBody] CalendarTripTemplateRequestDto dto)
    {
        var result = await _templateService.UpdateTemplate(id, dto);
        return result.Succeeded
            ? Ok(new { id = result.Data })
            : this.ToActionResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(string id)
    {
        var result = await _templateService.DeleteTemplate(id);
        return this.ToActionResult(result);
    }
}
