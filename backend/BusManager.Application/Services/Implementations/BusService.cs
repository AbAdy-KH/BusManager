using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations
{
    public class BusService : IBusService
    {
        private readonly IUnitOfWork _unitOfWork;

        public BusService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<Bus>> GetAllBuses()
        {
            return await _unitOfWork.Bus.GetAll();
        }

        public async Task<Bus?> GetBusById(string BusId)
        {
            return await _unitOfWork.Bus.Get(u => u.Id == BusId, tracked: false);
        }

        public async Task<ServiceResult> CreateBus(BusDto busDto)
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

        public async Task<ServiceResult<Bus>> UpdateBus(string BusId, BusDto busDto)
        {
            var bus = await _unitOfWork.Bus.Get(u => u.Id == BusId);
            if (bus == null)
            {
                return ServiceResult<Bus>.FailNotFound("Bus not found.");
            }

            var normalizedPlate = (busDto.PlateNumber ?? string.Empty).Trim();
            if (busDto.Number <= 0 || string.IsNullOrEmpty(normalizedPlate) || busDto.Capacity <= 0)
            {
                return ServiceResult<Bus>.FailValidation("Bus number, plate number, and capacity must be valid.");
            }

            var duplicate = await _unitOfWork.Bus.Get(
                b => b.Id != BusId && (b.Number == busDto.Number || b.PlateNumber == normalizedPlate),
                tracked: false);
            if (duplicate != null)
            {
                return ServiceResult<Bus>.FailConflict("Another bus already uses this bus number or plate number.");
            }

            bus.PlateNumber = normalizedPlate;
            bus.Capacity = busDto.Capacity;
            bus.Number = busDto.Number;
            bus.IsActive = busDto.IsActive;

            _unitOfWork.Bus.Update(bus);
            _unitOfWork.Save();
            return ServiceResult<Bus>.Ok(bus, "Bus updated successfully.");
        }

        public async Task<ServiceResult> DeleteBus(string BusId)
        {
            var bus = await _unitOfWork.Bus.Get(u => u.Id == BusId);
            if (bus == null)
            {
                return ServiceResult.FailNotFound("Bus not found.");
            }

            var hasAssignment = await _unitOfWork.BusDriver.Get(bd => bd.BusId == BusId, tracked: false);
            var hasTemplate = await _unitOfWork.CalendarTripTemplate.Get(ct => ct.BusId == BusId, tracked: false);
            if (hasAssignment != null || hasTemplate != null)
            {
                return ServiceResult.FailConflict(
                    "Cannot delete this bus because it is linked to attendance records or trip templates. Set it to Inactive instead.");
            }

            _unitOfWork.Bus.Delete(bus);
            _unitOfWork.Save();
            return ServiceResult.Ok("Bus deleted successfully.");
        }
    }
}
