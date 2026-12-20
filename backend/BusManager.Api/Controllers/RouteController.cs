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
public class RouteController : ControllerBase
{
    private readonly IRouteService _routeService;

    public RouteController(IRouteService routeService)
    {
        _routeService = routeService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<IEnumerable<RouteResponseDto>>> GetAll()
    {
        var routeList = await _routeService.GetAllRoutes();
        return Ok(routeList);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<RouteResponseDto>> GetById(string id)
    {
        var route = await _routeService.GetRouteById(id);
        if (route == null)
        {
            return NotFound(new { message = "Route not found." });
        }
        return Ok(route);
    }

    [HttpPost]
    [HttpPost("create")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Create([FromBody] RouteRequestDto routeDto)
    {
        var result = await _routeService.CreateRoute(routeDto);
        return this.ToActionResult(result);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RouteResponseDto>> Update(string id, [FromBody] RouteRequestDto routeDto)
    {
        var result = await _routeService.UpdateRoute(id, routeDto);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(string id)
    {
        var result = await _routeService.DeleteRoute(id);
        return this.ToActionResult(result);
    }
}
