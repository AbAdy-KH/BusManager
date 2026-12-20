using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Interfaces
{
    public interface IBusService
    {
        Task<IEnumerable<Bus>> GetAllBuses();
        Task<Bus?> GetBusById(string BusId);
        Task<ServiceResult> CreateBus(BusDto busDto);
        Task<ServiceResult<Bus>> UpdateBus(string BusId, BusDto busDto);
        Task<ServiceResult> DeleteBus(string BusId);
    }
}
