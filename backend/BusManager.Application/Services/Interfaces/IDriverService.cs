using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Drivers;
using BusManager.Application.Common.Results;

namespace BusManager.Application.Services.Interfaces;

public interface IDriverService
{
    Task<IEnumerable<DriverResponseDto>> GetAllDrivers();
    Task<DriverResponseDto?> GetDriverById(string id);
    Task<ServiceResult> CreateDriver(DriverRequestDto driverDto);
    Task<ServiceResult> UpdateDriver(string id, DriverRequestDto driverDto);
    Task<ServiceResult> DeleteDriver(string id);
}
