using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Routes;
using BusManager.Application.Common.Results;

namespace BusManager.Application.Services.Interfaces;

public interface IRouteService
{
    Task<IEnumerable<RouteResponseDto>> GetAllRoutes();
    Task<RouteResponseDto?> GetRouteById(string routeId);
    Task<ServiceResult> CreateRoute(RouteRequestDto routeDto);
    Task<ServiceResult<RouteResponseDto>> UpdateRoute(string routeId, RouteRequestDto routeDto);
    Task<ServiceResult> DeleteRoute(string routeId);
}
