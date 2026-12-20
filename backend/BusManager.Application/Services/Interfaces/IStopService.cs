using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Stops;
using BusManager.Application.Common.Results;

namespace BusManager.Application.Services.Interfaces;

public interface IStopPointService
{
    Task<IEnumerable<StopPointResponseDto>> GetAllStops();
    Task<StopPointResponseDto?> GetStopPointById(string stopPointId);
    Task<ServiceResult> CreateStopPoint(StopPointRequestDto stopPointDto);
    Task<ServiceResult<StopPointResponseDto>> UpdateStopPoint(string stopPointId, StopPointRequestDto stopPointDto);
    Task<ServiceResult> DeleteStopPoint(string stopPointId);
}
