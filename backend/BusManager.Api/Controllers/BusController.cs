using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Api.Common;
using BusManager.Application.Common.DTOs.Buses;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BusController : ControllerBase
{
    private readonly IBusService _busService;

    public BusController(IBusService busService)
    {
        _busService = busService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<IEnumerable<BusResponseDto>>> GetAll()
    {
        var busList = await _busService.GetAllBuses();
        return Ok(busList);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<ActionResult<BusResponseDto>> GetById(string id)
    {
        var bus = await _busService.GetBusById(id);
        if (bus == null)
        {
            return NotFound(new { message = "Bus not found." });
        }
        return Ok(bus);
    }

    [HttpPost]
    [HttpPost("create")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Create([FromBody] BusRequestDto busDto)
    {
        var result = await _busService.CreateBus(busDto);
        return this.ToActionResult(result);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<BusResponseDto>> Update(string id, [FromBody] BusRequestDto busDto)
    {
        var result = await _busService.UpdateBus(id, busDto);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(string id)
    {
        var result = await _busService.DeleteBus(id);
        return this.ToActionResult(result);
    }
}
