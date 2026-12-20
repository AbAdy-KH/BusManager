using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Buses;
using BusManager.Application.Common.Results;

namespace BusManager.Application.Services.Interfaces;

public interface IBusService
{
    Task<IEnumerable<BusResponseDto>> GetAllBuses();
    Task<BusResponseDto?> GetBusById(string busId);
    Task<ServiceResult> CreateBus(BusRequestDto busDto);
    Task<ServiceResult<BusResponseDto>> UpdateBus(string busId, BusRequestDto busDto);
    Task<ServiceResult> DeleteBus(string busId);
}
