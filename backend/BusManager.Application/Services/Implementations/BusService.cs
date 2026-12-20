using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Buses;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Results;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations;

public class BusService : IBusService
{
    private readonly IUnitOfWork _unitOfWork;

    public BusService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<BusResponseDto>> GetAllBuses()
    {
        var buses = await _unitOfWork.Bus.GetAll();
        return buses.Select(MapToResponseDto).ToList();
    }

    public async Task<BusResponseDto?> GetBusById(string busId)
    {
        var bus = await _unitOfWork.Bus.Get(u => u.Id == busId, tracked: false);
        return bus == null ? null : MapToResponseDto(bus);
    }

    public async Task<ServiceResult> CreateBus(BusRequestDto busDto)
    {
        var normalizedPlate = (busDto.PlateNumber ?? string.Empty).Trim();
        if (busDto.Number <= 0 || string.IsNullOrEmpty(normalizedPlate) || busDto.Capacity <= 0)
        {
            return ServiceResult.FailValidation("Bus number, plate number, and capacity must be valid.");
        }

        var existing = await _unitOfWork.Bus.Get(
            b => b.Number == busDto.Number || b.PlateNumber == normalizedPlate,
            tracked: false);
        if (existing != null)
        {
            return ServiceResult.FailConflict("A bus with the same number or plate number already exists.");
        }

        var newBus = new Bus
        {
            Capacity = busDto.Capacity,
            IsActive = busDto.IsActive,
            Number = busDto.Number,
            PlateNumber = normalizedPlate
        };

        _unitOfWork.Bus.Add(newBus);
        _unitOfWork.Save();
        return ServiceResult.Ok("Bus created successfully.");
    }

    public async Task<ServiceResult<BusResponseDto>> UpdateBus(string busId, BusRequestDto busDto)
    {
        var bus = await _unitOfWork.Bus.Get(u => u.Id == busId);
        if (bus == null)
        {
            return ServiceResult<BusResponseDto>.FailNotFound("Bus not found.");
        }

        var normalizedPlate = (busDto.PlateNumber ?? string.Empty).Trim();
        if (busDto.Number <= 0 || string.IsNullOrEmpty(normalizedPlate) || busDto.Capacity <= 0)
        {
            return ServiceResult<BusResponseDto>.FailValidation("Bus number, plate number, and capacity must be valid.");
        }

        var duplicate = await _unitOfWork.Bus.Get(
            b => b.Id != busId && (b.Number == busDto.Number || b.PlateNumber == normalizedPlate),
            tracked: false);
        if (duplicate != null)
        {
            return ServiceResult<BusResponseDto>.FailConflict("Another bus already uses this bus number or plate number.");
        }

        bus.PlateNumber = normalizedPlate;
        bus.Capacity = busDto.Capacity;
        bus.Number = busDto.Number;
        bus.IsActive = busDto.IsActive;

        _unitOfWork.Bus.Update(bus);
        _unitOfWork.Save();
        return ServiceResult<BusResponseDto>.Ok(MapToResponseDto(bus), "Bus updated successfully.");
    }

    public async Task<ServiceResult> DeleteBus(string busId)
    {
        var bus = await _unitOfWork.Bus.Get(u => u.Id == busId);
        if (bus == null)
        {
            return ServiceResult.FailNotFound("Bus not found.");
        }

        var hasAssignment = await _unitOfWork.BusDriver.Get(bd => bd.BusId == busId, tracked: false);
        var hasTemplate = await _unitOfWork.CalendarTripTemplate.Get(ct => ct.BusId == busId, tracked: false);
        if (hasAssignment != null || hasTemplate != null)
        {
            return ServiceResult.FailConflict(
                "Cannot delete this bus because it is linked to attendance records or trip templates. Set it to Inactive instead.");
        }

        _unitOfWork.Bus.Delete(bus);
        _unitOfWork.Save();
        return ServiceResult.Ok("Bus deleted successfully.");
    }

    private static BusResponseDto MapToResponseDto(Bus b) =>
        new(b.Id, b.Number, b.PlateNumber, b.Capacity, b.IsActive);
}
