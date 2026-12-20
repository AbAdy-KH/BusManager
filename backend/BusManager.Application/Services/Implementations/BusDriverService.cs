using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Time;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services
{
    public class BusDriverService : IBusDriverService
    {
        private readonly IUnitOfWork _unitOfWork;

        public BusDriverService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<BusDriverListDto>> GetAllAssignments(DateTime? date = null)
        {
            Expression<Func<BusDriver, bool>>? filter = null;
            if (date != null)
            {
                var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(date.Value);
                filter = b => b.CreatedAt >= startUtc && b.CreatedAt < endUtc;
            }

            var assignments = await _unitOfWork.BusDriver.GetAll(filter, "Bus,Driver");
            var result = new List<BusDriverListDto>();

            foreach (var a in assignments)
            {
                result.Add(new BusDriverListDto(
                    a.Id,
                    a.BusId,
                    a.Bus?.Number,
                    a.Bus?.PlateNumber,
                    a.DriverId,
                    a.Driver?.Name,
                    a.Driver?.LicenseNumber,
                    a.CreatedAt
                ));
            }

            return result;
        }

        public async Task<BusDriverListDto?> GetAssignmentById(string id)
        {
            var a = await _unitOfWork.BusDriver.Get(u => u.Id == id, "Bus,Driver", tracked: false);
            if (a == null) return null;

            return new BusDriverListDto(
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

        public async Task<BusDriverListDto?> GetTodayAssignmentByDriverId(string driverId)
        {
            var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(AppTime.TodayLocalDate);

            var a = await _unitOfWork.BusDriver.Get(
                u => u.DriverId == driverId && u.CreatedAt >= startUtc && u.CreatedAt < endUtc,
                "Bus,Driver",
                tracked: false
            );

            if (a == null) return null;

            return new BusDriverListDto(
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

        public async Task<bool> CreateBusDriver(BusDriverDto busDriverDto)
        {
            var bus = await _unitOfWork.Bus.Get(b => b.Id == busDriverDto.BusId, tracked: false);
            var driver = await _unitOfWork.Driver.Get(d => d.Id == busDriverDto.DriverId, tracked: false);
            if (bus == null || driver == null)
            {
                return false;
            }

            var createdAtUtc = busDriverDto.CreatedAt != default
                ? AppTime.ToUtc(busDriverDto.CreatedAt)
                : DateTime.UtcNow;
            var localDate = AppTime.ToLocalDate(createdAtUtc);
            var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(localDate);

            // Prevent duplicate exact same driver+bus assignment on the same operational day
            var existing = await _unitOfWork.BusDriver.Get(
                b => b.DriverId == busDriverDto.DriverId &&
                     b.BusId == busDriverDto.BusId &&
                     b.CreatedAt >= startUtc &&
                     b.CreatedAt < endUtc,
                tracked: false
            );
            if (existing != null)
            {
                return true;
            }

            var busDriver = new BusDriver
            {
                BusId = busDriverDto.BusId,
                DriverId = busDriverDto.DriverId,
                CreatedAt = createdAtUtc
            };

            _unitOfWork.BusDriver.Add(busDriver);
            int rowsAffected = _unitOfWork.Save();
            return rowsAffected > 0;
        }

        public async Task<BusDriver?> UpdateBusDriver(string busDriverId, BusDriverDto busDriverDto)
        {
            var busDriver = await _unitOfWork.BusDriver.Get(u => u.Id == busDriverId);
            if (busDriver == null) return null;

            busDriver.BusId = busDriverDto.BusId;
            busDriver.DriverId = busDriverDto.DriverId;
            if (busDriverDto.CreatedAt != default)
            {
                busDriver.CreatedAt = AppTime.ToUtc(busDriverDto.CreatedAt);
            }

            _unitOfWork.BusDriver.Update(busDriver);
            _unitOfWork.Save();
            return busDriver;
        }

        public async Task<bool> DeleteBusDriver(string busDriverId)
        {
            var busDriver = await _unitOfWork.BusDriver.Get(u => u.Id == busDriverId);
            if (busDriver == null) return false;

            _unitOfWork.BusDriver.Delete(busDriver);
            int rowsAffected = _unitOfWork.Save();
            return rowsAffected > 0;
        }
    }
}
