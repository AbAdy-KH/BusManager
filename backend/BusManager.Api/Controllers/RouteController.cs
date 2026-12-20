using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Route = BusManager.Domain.Entities.Route;

namespace BusManager.Api.Controllers
{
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
            return Ok(routeList.Select(ToResponseDto));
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
            return Ok(ToResponseDto(route));
        }

        [HttpPost]
        [HttpPost("create")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Create([FromBody] RouteDto routeDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _routeService.CreateRoute(routeDto);
            if (!result.Succeeded)
            {
                return BadRequest(new { message = result.Message });
            }
            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<RouteResponseDto>> Update(string id, [FromBody] RouteDto routeDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _routeService.UpdateRoute(id, routeDto);
            return result.Status switch
            {
                ServiceResultStatus.NotFound => NotFound(new { message = result.Message }),
                ServiceResultStatus.Conflict or ServiceResultStatus.ValidationError => BadRequest(new { message = result.Message }),
                _ => Ok(ToResponseDto(result.Data!))
            };
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string id)
        {
            var isDeleted = await _routeService.DeleteRoute(id);
            if (!isDeleted)
            {
                return NotFound(new { message = "Route not found." });
            }

            return Ok(new { success = true, message = "Route deleted successfully." });
        }

        private static RouteResponseDto ToResponseDto(Route r) =>
            new(r.Id, r.Name, r.Code);
    }
}
