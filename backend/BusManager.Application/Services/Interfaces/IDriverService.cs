using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;

namespace BusManager.Application.Services.Interfaces
{
    public interface IDriverService
    {
        Task<IEnumerable<DriverListDto>> GetAllDrivers();
        Task<DriverDto?> GetDriverById(string id);
        Task<ServiceResult> CreateDriver(DriverDto driverDto);
        Task<ServiceResult> UpdateDriver(string id, DriverDto driverDto);
        Task<ServiceResult> DeleteDriver(string id);
    }
}
