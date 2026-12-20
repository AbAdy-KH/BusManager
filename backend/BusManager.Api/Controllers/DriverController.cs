using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Api.Common;
using BusManager.Application.Common.DTOs.Drivers;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DriverController : ControllerBase
{
    private readonly IDriverService _driverService;

    public DriverController(IDriverService driverService)
    {
        _driverService = driverService;
    }

    [HttpGet("all")]
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<DriverResponseDto>>> GetAll()
    {
        var driversList = await _driverService.GetAllDrivers();
        return Ok(driversList);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<DriverResponseDto>> Get(string id)
    {
        var driver = await _driverService.GetDriverById(id);
        if (driver == null) return NotFound(new { message = "Driver not found." });
        return Ok(driver);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Create([FromBody] DriverRequestDto driverDto)
    {
        var result = await _driverService.CreateDriver(driverDto);
        return this.ToActionResult(result);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Update(string id, [FromBody] DriverRequestDto driverDto)
    {
        var result = await _driverService.UpdateDriver(id, driverDto);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(string id)
    {
        var result = await _driverService.DeleteDriver(id);
        return this.ToActionResult(result);
    }
}
