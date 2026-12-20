using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Api.Common;
using BusManager.Application.Common.DTOs.Routes;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RouteStopController : ControllerBase
{
    private readonly IRouteStopService _routeStopService;

    public RouteStopController(IRouteStopService routeStopService)
    {
        _routeStopService = routeStopService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<IEnumerable<RouteStopResponseDto>>> GetAll([FromQuery] string? routeId = null)
    {
        var result = await _routeStopService.GetAllRouteStops(routeId);
        return Ok(result);
    }

    [HttpGet("route/{routeId}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<IEnumerable<RouteStopResponseDto>>> GetByRoute(string routeId)
    {
        var result = await _routeStopService.GetStopsByRouteId(routeId);
        return Ok(result);
    }

    [HttpGet("{routeId}/{stopPointId}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<RouteStopResponseDto>> GetById(string routeId, string stopPointId)
    {
        var result = await _routeStopService.GetRouteStop(routeId, stopPointId);
        if (result == null)
        {
            return NotFound(new { message = "Route stop not found." });
        }
        return Ok(result);
    }

    [HttpPost]
    [HttpPost("add")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> AddStopToRoute([FromBody] RouteStopRequestDto dto)
    {
        var result = await _routeStopService.AddStopToRoute(dto);
        return this.ToActionResult(result);
    }

    [HttpPut("{routeId}/{stopPointId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RouteStopResponseDto>> Update(
        string routeId,
        string stopPointId,
        [FromBody] RouteStopRequestDto dto)
    {
        var result = await _routeStopService.UpdateRouteStop(routeId, stopPointId, dto);
        return this.ToActionResult(result);
    }

    [HttpDelete("{routeId}/{stopPointId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(string routeId, string stopPointId)
    {
        var result = await _routeStopService.RemoveStopFromRoute(routeId, stopPointId);
        return this.ToActionResult(result);
    }
}
