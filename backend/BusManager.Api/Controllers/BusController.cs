using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Controllers
{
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
        public async Task<ActionResult<IEnumerable<Bus>>> GetAll()
        {
            var busList = await _busService.GetAllBuses();
            return Ok(busList);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Driver")]
        public async Task<ActionResult<Bus>> GetById(string id)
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
        public async Task<ActionResult> Create([FromBody] BusDto busDto)
        {
            var result = await _busService.CreateBus(busDto);
            if (!result.Succeeded)
            {
                return BadRequest(new { message = result.Message });
            }
            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Bus>> Update(string id, [FromBody] BusDto busDto)
        {
            var result = await _busService.UpdateBus(id, busDto);
            return result.Status switch
            {
                ServiceResultStatus.NotFound => NotFound(new { message = result.Message }),
                ServiceResultStatus.Conflict or ServiceResultStatus.ValidationError => BadRequest(new { message = result.Message }),
                _ => Ok(result.Data)
            };
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string id)
        {
            var result = await _busService.DeleteBus(id);
            return result.Status switch
            {
                ServiceResultStatus.NotFound => NotFound(new { message = result.Message }),
                ServiceResultStatus.Conflict or ServiceResultStatus.ValidationError => BadRequest(new { message = result.Message }),
                _ => Ok(new { success = true, message = result.Message })
            };
        }
    }
}
