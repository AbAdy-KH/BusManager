using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Attendance;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Results;
using BusManager.Application.Common.Time;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations;

public class BusDriverService : IBusDriverService
{
    private readonly IUnitOfWork _unitOfWork;

    public BusDriverService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<BusDriverResponseDto>> GetAllAssignments(DateTime? date = null)
    {
        Expression<Func<BusDriver, bool>>? filter = null;
        if (date != null)
        {
            var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(date.Value);
            filter = b => b.CreatedAt >= startUtc && b.CreatedAt < endUtc;
        }

        var assignments = await _unitOfWork.BusDriver.GetAll(filter, "Bus,Driver");
        return assignments.Select(MapToResponseDto).ToList();
    }

    public async Task<BusDriverResponseDto?> GetAssignmentById(string id)
    {
        var assignment = await _unitOfWork.BusDriver.Get(u => u.Id == id, "Bus,Driver", tracked: false);
        return assignment == null ? null : MapToResponseDto(assignment);
    }

    public async Task<BusDriverResponseDto?> GetTodayAssignmentByDriverId(string driverId)
    {
        var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(AppTime.TodayLocalDate);

        var assignment = await _unitOfWork.BusDriver.Get(
            u => u.DriverId == driverId && u.CreatedAt >= startUtc && u.CreatedAt < endUtc,
            "Bus,Driver",
            tracked: false);

        return assignment == null ? null : MapToResponseDto(assignment);
    }

    public async Task<ServiceResult> CreateBusDriver(BusDriverRequestDto busDriverDto)
    {
        var bus = await _unitOfWork.Bus.Get(b => b.Id == busDriverDto.BusId, tracked: false);
        var driver = await _unitOfWork.Driver.Get(d => d.Id == busDriverDto.DriverId, tracked: false);
        if (bus == null || driver == null)
        {
            return ServiceResult.FailValidation("Invalid bus or driver specified.");
        }

        var createdAtUtc = busDriverDto.CreatedAt != default
            ? AppTime.ToUtc(busDriverDto.CreatedAt)
            : DateTime.UtcNow;
        var localDate = AppTime.ToLocalDate(createdAtUtc);
        var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(localDate);

        var existing = await _unitOfWork.BusDriver.Get(
            b => b.DriverId == busDriverDto.DriverId &&
                 b.BusId == busDriverDto.BusId &&
                 b.CreatedAt >= startUtc &&
                 b.CreatedAt < endUtc,
            tracked: false);
        if (existing != null)
        {
            return ServiceResult.Ok("Bus already assigned to driver for this date.");
        }

        var busDriver = new BusDriver
        {
            BusId = busDriverDto.BusId,
            DriverId = busDriverDto.DriverId,
            CreatedAt = createdAtUtc
        };

        _unitOfWork.BusDriver.Add(busDriver);
        _unitOfWork.Save();
        return ServiceResult.Ok("Bus assigned to driver successfully.");
    }

    public async Task<ServiceResult<BusDriverResponseDto>> UpdateBusDriver(string busDriverId, BusDriverRequestDto busDriverDto)
    {
        var busDriver = await _unitOfWork.BusDriver.Get(u => u.Id == busDriverId);
        if (busDriver == null)
        {
            return ServiceResult<BusDriverResponseDto>.FailNotFound("Assignment not found.");
        }

        busDriver.BusId = busDriverDto.BusId;
        busDriver.DriverId = busDriverDto.DriverId;
        if (busDriverDto.CreatedAt != default)
        {
            busDriver.CreatedAt = AppTime.ToUtc(busDriverDto.CreatedAt);
        }

        _unitOfWork.BusDriver.Update(busDriver);
        _unitOfWork.Save();

        var reloaded = await GetAssignmentById(busDriver.Id);
        return ServiceResult<BusDriverResponseDto>.Ok(reloaded ?? MapToResponseDto(busDriver));
    }

    public async Task<ServiceResult> DeleteBusDriver(string busDriverId)
    {
        var busDriver = await _unitOfWork.BusDriver.Get(u => u.Id == busDriverId);
        if (busDriver == null)
        {
            return ServiceResult.FailNotFound("Assignment not found.");
        }

        _unitOfWork.BusDriver.Delete(busDriver);
        _unitOfWork.Save();
        return ServiceResult.Ok("Assignment removed successfully.");
    }

    private static BusDriverResponseDto MapToResponseDto(BusDriver a) => new(
        a.Id,
        a.BusId,
        a.Bus?.Number,
        a.Bus?.PlateNumber,
        a.DriverId,
        a.Driver?.Name,
        a.Driver?.LicenseNumber,
        a.CreatedAt
    );
}
