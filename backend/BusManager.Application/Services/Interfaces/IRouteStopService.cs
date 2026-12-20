using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Routes;
using BusManager.Application.Common.Results;

namespace BusManager.Application.Services.Interfaces;

public interface IRouteStopService
{
    Task<IEnumerable<RouteStopResponseDto>> GetAllRouteStops(string? routeId = null);
    Task<IEnumerable<RouteStopResponseDto>> GetStopsByRouteId(string routeId);
    Task<RouteStopResponseDto?> GetRouteStop(string routeId, string stopPointId);
    Task<ServiceResult> AddStopToRoute(RouteStopRequestDto routeStopDto);
    Task<ServiceResult<RouteStopResponseDto>> UpdateRouteStop(string routeId, string stopPointId, RouteStopRequestDto routeStopDto);
    Task<ServiceResult> RemoveStopFromRoute(string routeId, string stopPointId);
}
