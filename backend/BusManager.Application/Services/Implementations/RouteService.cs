using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations
{
    public class RouteService : IRouteService
    {
        private readonly IUnitOfWork _unitOfWork;

        public RouteService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<Route>> GetAllRoutes()
        {
            return await _unitOfWork.Route.GetAll();
        }

        public async Task<Route?> GetRouteById(string routeId)
        {
            return await _unitOfWork.Route.Get(r => r.Id == routeId, tracked: false);
        }

        public async Task<ServiceResult> CreateRoute(RouteDto routeDto)
        {
            var normalizedName = (routeDto.Name ?? string.Empty).Trim();
            var normalizedCode = (routeDto.Code ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(normalizedName) || string.IsNullOrEmpty(normalizedCode))
            {
                return ServiceResult.FailValidation("Route name and code are required.");
            }

            var existing = await _unitOfWork.Route.Get(r => r.Code == normalizedCode, tracked: false);
            if (existing != null)
            {
                return ServiceResult.FailConflict($"Route code '{normalizedCode}' is already in use.");
            }

            var newRoute = new Route
            {
                Name = normalizedName,
                Code = normalizedCode
            };

            _unitOfWork.Route.Add(newRoute);
            _unitOfWork.Save();
            return ServiceResult.Ok("Route created successfully.");
        }

        public async Task<ServiceResult<Route>> UpdateRoute(string routeId, RouteDto routeDto)
        {
            var route = await _unitOfWork.Route.Get(r => r.Id == routeId);
            if (route == null)
            {
                return ServiceResult<Route>.FailNotFound("Route not found.");
            }

            var normalizedName = (routeDto.Name ?? string.Empty).Trim();
            var normalizedCode = (routeDto.Code ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(normalizedName) || string.IsNullOrEmpty(normalizedCode))
            {
                return ServiceResult<Route>.FailValidation("Route name and code are required.");
            }

            var duplicate = await _unitOfWork.Route.Get(
                r => r.Id != routeId && r.Code == normalizedCode,
                tracked: false);
            if (duplicate != null)
            {
                return ServiceResult<Route>.FailConflict($"Another route already uses code '{normalizedCode}'.");
            }

            route.Name = normalizedName;
            route.Code = normalizedCode;

            _unitOfWork.Route.Update(route);
            _unitOfWork.Save();
            return ServiceResult<Route>.Ok(route, "Route updated successfully.");
        }

        public async Task<bool> DeleteRoute(string routeId)
        {
            var route = await _unitOfWork.Route.Get(r => r.Id == routeId);
            if (route == null)
            {
                return false;
            }

            var linkedTrips = await _unitOfWork.Trip.GetAll(t => t.RouteId == routeId);
            foreach (var trip in linkedTrips)
            {
                trip.RouteId = null;
                _unitOfWork.Trip.Update(trip);
            }

            _unitOfWork.Route.Delete(route);
            _unitOfWork.Save();
            return true;
        }
    }
}
