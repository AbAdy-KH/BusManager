using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers
{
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
        public async Task<ActionResult<IEnumerable<DriverListDto>>> GetAll()
        {
            var driversList = await _driverService.GetAllDrivers();
            return Ok(driversList);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<DriverDto>> Get(string id)
        {
            var driver = await _driverService.GetDriverById(id);
            if (driver == null) return NotFound(new { message = "Driver not found." });
            return Ok(driver);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Create([FromBody] DriverDto driverDto)
        {
            var result = await _driverService.CreateDriver(driverDto);
            return MapResult(result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Update(string id, [FromBody] DriverDto driverDto)
        {
            var result = await _driverService.UpdateDriver(id, driverDto);
            return MapResult(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Delete(string id)
        {
            var result = await _driverService.DeleteDriver(id);
            return MapResult(result);
        }

        private ActionResult MapResult(ServiceResult result) => result.Status switch
        {
            ServiceResultStatus.NotFound => NotFound(new { message = result.Message }),
            ServiceResultStatus.Conflict => BadRequest(new { message = result.Message }),
            ServiceResultStatus.ValidationError => BadRequest(new { message = result.Message }),
            _ => Ok(new { success = true, message = result.Message })
        };
    }
}
