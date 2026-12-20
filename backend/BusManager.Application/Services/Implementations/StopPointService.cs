using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations
{
    public class StopPointService : IStopPointService
    {
        private readonly IUnitOfWork _unitOfWork;

        public StopPointService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> CreateStopPoint(StopPointDto stopPointDto)
        {
            if (string.IsNullOrWhiteSpace(stopPointDto.Name))
            {
                return false;
            }

            var stopPoint = new StopPoint
            {
                Address = stopPointDto.Address,
                IsActive = stopPointDto.IsActive,
                IsDropPoint = stopPointDto.IsDropPoint,
                Latitude = stopPointDto.Latitude,
                Longitude = stopPointDto.Longitude,
                Name = stopPointDto.Name.Trim()
            };

            _unitOfWork.Stop.Add(stopPoint);
            _unitOfWork.Save();
            return true;
        }

        public async Task<ServiceResult> DeleteStopPoint(string stopPointId)
        {
            var stopPoint = await _unitOfWork.Stop.Get(u => u.Id == stopPointId);
            if (stopPoint == null)
            {
                return ServiceResult.FailNotFound("Stop point not found.");
            }

            var linkedRouteStop = await _unitOfWork.RouteStop.Get(
                rs => rs.StopPointId == stopPointId,
                tracked: false);
            if (linkedRouteStop != null)
            {
                return ServiceResult.FailConflict(
                    "Cannot delete this stop point because it is assigned to one or more routes. Remove it from routes first or set it to Inactive.");
            }

            _unitOfWork.Stop.Delete(stopPoint);
            _unitOfWork.Save();
            return ServiceResult.Ok("Stop point deleted successfully.");
        }

        public async Task<IEnumerable<StopPoint>> GetAllStops()
        {
            return await _unitOfWork.Stop.GetAll();
        }

        public async Task<StopPoint?> GetStopPointById(string StopPointId)
        {
            return await _unitOfWork.Stop.Get(u => u.Id == StopPointId, tracked: false);
        }

        public async Task<StopPoint?> UpdateStopPoint(string stopPointId, StopPointDto stopPointDto)
        {
            var stopPoint = await _unitOfWork.Stop.Get(u => u.Id == stopPointId);
            if (stopPoint == null)
            {
                return null;
            }

            stopPoint.Address = stopPointDto.Address;
            stopPoint.IsActive = stopPointDto.IsActive;
            stopPoint.IsDropPoint = stopPointDto.IsDropPoint;
            stopPoint.Latitude = stopPointDto.Latitude;
            stopPoint.Longitude = stopPointDto.Longitude;
            stopPoint.Name = (stopPointDto.Name ?? string.Empty).Trim();

            _unitOfWork.Stop.Update(stopPoint);
            _unitOfWork.Save();
            return stopPoint;
        }
    }
}
