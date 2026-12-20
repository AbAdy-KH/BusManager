using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Stops;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Results;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations;

public class StopPointService : IStopPointService
{
    private readonly IUnitOfWork _unitOfWork;

    public StopPointService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<StopPointResponseDto>> GetAllStops()
    {
        var stops = await _unitOfWork.Stop.GetAll();
        return stops.Select(MapToResponseDto).ToList();
    }

    public async Task<StopPointResponseDto?> GetStopPointById(string stopPointId)
    {
        var stop = await _unitOfWork.Stop.Get(u => u.Id == stopPointId, tracked: false);
        return stop == null ? null : MapToResponseDto(stop);
    }

    public async Task<ServiceResult> CreateStopPoint(StopPointRequestDto stopPointDto)
    {
        if (string.IsNullOrWhiteSpace(stopPointDto.Name))
        {
            return ServiceResult.FailValidation("Stop name is required.");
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
        return ServiceResult.Ok("Stop point created successfully.");
    }

    public async Task<ServiceResult<StopPointResponseDto>> UpdateStopPoint(string stopPointId, StopPointRequestDto stopPointDto)
    {
        var stopPoint = await _unitOfWork.Stop.Get(u => u.Id == stopPointId);
        if (stopPoint == null)
        {
            return ServiceResult<StopPointResponseDto>.FailNotFound("Stop point not found.");
        }

        if (string.IsNullOrWhiteSpace(stopPointDto.Name))
        {
            return ServiceResult<StopPointResponseDto>.FailValidation("Stop name is required.");
        }

        stopPoint.Address = stopPointDto.Address;
        stopPoint.IsActive = stopPointDto.IsActive;
        stopPoint.IsDropPoint = stopPointDto.IsDropPoint;
        stopPoint.Latitude = stopPointDto.Latitude;
        stopPoint.Longitude = stopPointDto.Longitude;
        stopPoint.Name = stopPointDto.Name.Trim();

        _unitOfWork.Stop.Update(stopPoint);
        _unitOfWork.Save();
        return ServiceResult<StopPointResponseDto>.Ok(MapToResponseDto(stopPoint), "Stop point updated successfully.");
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

    private static StopPointResponseDto MapToResponseDto(StopPoint s) => new(
        s.Id,
        s.Name,
        s.Address,
        s.Latitude,
        s.Longitude,
        s.IsDropPoint,
        s.IsActive
    );
}
