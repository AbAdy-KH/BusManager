using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Interfaces
{
    public interface IRouteService
    {
        Task<IEnumerable<Route>> GetAllRoutes();
        Task<Route?> GetRouteById(string routeId);
        Task<ServiceResult> CreateRoute(RouteDto routeDto);
        Task<ServiceResult<Route>> UpdateRoute(string routeId, RouteDto routeDto);
        Task<bool> DeleteRoute(string routeId);
    }
}
