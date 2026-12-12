using System.Linq.Expressions;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations
{
    public class TripService : ITripService
    {
        private readonly IUnitOfWork _unitOfWork;

        public TripService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<TripListDto>> GetTripsList(DateTime? date = null)
        {
            Expression<Func<Trip, bool>>? filter = null;
            if (date != null)
            {
                var startDate = date.Value.Date;
                var endDate = startDate.AddDays(1);

                filter = (t => t.ScheduledStartTime >= startDate && t.ScheduledStartTime < endDate);
            }

            var tripList = await _unitOfWork.Trip.GetAll(
                filter,
                "BusDriver, BusDriver.Driver, BusDriver.Bus, Route, ServiceCalendar"
            );

            var tripListDto = new List<TripListDto>();

            foreach (var trip in tripList)
            {
                tripListDto.Add(
                    new TripListDto(
                        trip.Id,
                        trip.BusDriver?.Driver?.Name,
                        trip.BusDriver?.Bus?.Number,
                        trip.RouteId,
                        trip.Route?.Name,
                        trip.Status.ToString(),
                        trip.ScheduledStartTime,
                        trip.ScheduledArrivalTime,
                        trip.Direction.ToString(),
                        trip.ActualStartTime,
                        trip.ActualArrivalTime,
                        trip.ServiceCalendarId,
                        trip.ServiceCalendar?.Name
                    )
                );
            }

            return tripListDto;
        }

        public async Task<Trip?> GetByIdAsync(string id)
        {
            return await _unitOfWork.Trip.Get(t => t.Id == id);
        }

        public async Task<Trip> CreateAsync(TripDto dto)
        {
            var trip = new Trip
            {
                BusDriverId = dto.BusDriverId,
                RouteId = string.IsNullOrWhiteSpace(dto.RouteId) ? null : dto.RouteId,
                ServiceCalendarId = string.IsNullOrWhiteSpace(dto.ServiceCalendarId) ? null : dto.ServiceCalendarId,
                ScheduledStartTime = dto.ScheduledStartTime.ToLocalTime(),
                ScheduledArrivalTime = dto.ScheduledArrivalTime.ToLocalTime(),
                Direction = dto.Direction,
                Notes = dto.Notes,
                Status = TripStatus.Scheduled
            };

            _unitOfWork.Trip.Add(trip);
            _unitOfWork.Save();
            return trip;
        }

        public async Task<Trip?> UpdateAsync(string id, TripDto dto)
        {
            var trip = await _unitOfWork.Trip.Get(t => t.Id == id);
            if (trip == null)
                return null;

            trip.BusDriverId = dto.BusDriverId;
            trip.RouteId = string.IsNullOrWhiteSpace(dto.RouteId) ? null : dto.RouteId;
            trip.ServiceCalendarId = string.IsNullOrWhiteSpace(dto.ServiceCalendarId) ? null : dto.ServiceCalendarId;
            trip.ScheduledStartTime = dto.ScheduledStartTime.ToLocalTime();
            trip.ScheduledArrivalTime = dto.ScheduledArrivalTime.ToLocalTime();
            trip.Direction = dto.Direction;
            trip.Notes = dto.Notes;

            _unitOfWork.Trip.Update(trip);
            _unitOfWork.Save();
            return trip;
        }

        public async Task DeleteAsync(string id)
        {
            var trip = await _unitOfWork.Trip.Get(t => t.Id == id);
            if (trip == null) return;
            _unitOfWork.Trip.Delete(trip);
            _unitOfWork.Save();
        }

        public async Task<Trip?> StartTripAsync(string id)
        {
            var trip = await _unitOfWork.Trip.Get(t => t.Id == id);
            if (trip == null) return null;

            trip.Status = TripStatus.InProgress;
            trip.ActualStartTime = DateTime.UtcNow;

            _unitOfWork.Trip.Update(trip);
            _unitOfWork.Save();
            return trip;
        }

        public async Task<Trip?> CancelStartTripAsync(string id)
        {
            var trip = await _unitOfWork.Trip.Get(t => t.Id == id);
            if (trip == null || trip.Status != TripStatus.InProgress) return null;

            trip.Status = TripStatus.Scheduled;
            trip.ActualStartTime = null;

            _unitOfWork.Trip.Update(trip);
            _unitOfWork.Save();
            return trip;
        }

        public async Task<Trip?> EndTripAsync(string id)
        {
            var trip = await _unitOfWork.Trip.Get(t => t.Id == id);
            if (trip == null) return null;

            trip.Status = TripStatus.Completed;
            trip.ActualArrivalTime = DateTime.UtcNow;
            if (trip.ActualStartTime == null)
            {
                trip.ActualStartTime = trip.ScheduledStartTime;
            }

            _unitOfWork.Trip.Update(trip);
            _unitOfWork.Save();
            return trip;
        }
    }
}
