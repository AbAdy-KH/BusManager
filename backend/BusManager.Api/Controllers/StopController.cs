using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Api.Common;
using BusManager.Application.Common.DTOs.Stops;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StopController : ControllerBase
{
    private readonly IStopPointService _stopService;

    public StopController(IStopPointService stopService)
    {
        _stopService = stopService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<IEnumerable<StopPointResponseDto>>> GetAll()
    {
        var stopsList = await _stopService.GetAllStops();
        return Ok(stopsList);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<StopPointResponseDto>> GetById(string id)
    {
        var stopPoint = await _stopService.GetStopPointById(id);
        if (stopPoint == null)
        {
            return NotFound(new { message = "Stop point not found." });
        }
        return Ok(stopPoint);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Create([FromBody] StopPointRequestDto stopPointDto)
    {
        var result = await _stopService.CreateStopPoint(stopPointDto);
        return this.ToActionResult(result);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<StopPointResponseDto>> Update(string id, [FromBody] StopPointRequestDto stopPointDto)
    {
        var result = await _stopService.UpdateStopPoint(id, stopPointDto);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(string id)
    {
        var result = await _stopService.DeleteStopPoint(id);
        return this.ToActionResult(result);
    }
}
