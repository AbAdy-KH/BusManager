using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Attendance;
using BusManager.Application.Common.Results;

namespace BusManager.Application.Services.Interfaces;

public interface IBusDriverService
{
    Task<IEnumerable<BusDriverResponseDto>> GetAllAssignments(DateTime? date = null);
    Task<BusDriverResponseDto?> GetAssignmentById(string id);
    Task<BusDriverResponseDto?> GetTodayAssignmentByDriverId(string driverId);
    Task<ServiceResult> CreateBusDriver(BusDriverRequestDto busDriverDto);
    Task<ServiceResult<BusDriverResponseDto>> UpdateBusDriver(string busDriverId, BusDriverRequestDto busDriverDto);
    Task<ServiceResult> DeleteBusDriver(string busDriverId);
}
