using System.Linq.Expressions;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Time;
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
                var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(date.Value);
                filter = t => t.ScheduledStartTime >= startUtc && t.ScheduledStartTime < endUtc;
            }

            var tripList = await _unitOfWork.Trip.GetAll(
                filter,
                "BusDriver, BusDriver.Driver, BusDriver.Bus, Route, ServiceCalendar"
            );

            return MapToTripListDtos(tripList);
        }

        public async Task<IEnumerable<TripListDto>> GetMyTripsAsync(string driverId, DateTime? date = null)
        {
            Expression<Func<Trip, bool>> filter;
            if (date != null)
            {
                var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(date.Value);
                filter = t => t.BusDriver != null &&
                              t.BusDriver.DriverId == driverId &&
                              t.ScheduledStartTime >= startUtc &&
                              t.ScheduledStartTime < endUtc;
            }
            else
            {
                filter = t => t.BusDriver != null && t.BusDriver.DriverId == driverId;
            }

            var tripList = await _unitOfWork.Trip.GetAll(
                filter,
                "BusDriver, BusDriver.Driver, BusDriver.Bus, Route, ServiceCalendar"
            );

            return MapToTripListDtos(tripList);
        }

        public async Task<Trip?> GetByIdAsync(string id)
        {
            return await _unitOfWork.Trip.Get(t => t.Id == id, "BusDriver", tracked: false);
        }

        public async Task<Trip> CreateAsync(TripDto dto)
        {
            var trip = new Trip
            {
                BusDriverId = dto.BusDriverId,
                RouteId = string.IsNullOrWhiteSpace(dto.RouteId) ? null : dto.RouteId,
                ServiceCalendarId = string.IsNullOrWhiteSpace(dto.ServiceCalendarId) ? null : dto.ServiceCalendarId,
                ScheduledStartTime = AppTime.ToUtc(dto.ScheduledStartTime),
                ScheduledArrivalTime = AppTime.ToUtc(dto.ScheduledArrivalTime),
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
            trip.ScheduledStartTime = AppTime.ToUtc(dto.ScheduledStartTime);
            trip.ScheduledArrivalTime = AppTime.ToUtc(dto.ScheduledArrivalTime);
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

        public async Task<TripActionResult> StartTripAsync(string id, string currentUserId, bool isAdmin)
        {
            var (trip, busDriver, error) = await LoadAndAuthorizeTripAsync(id, currentUserId, isAdmin);
            if (error != null) return error;

            if (trip!.Status != TripStatus.Scheduled)
            {
                return new TripActionResult(TripActionStatus.InvalidState, Message: "Only scheduled trips can be started.");
            }

            if (busDriver != null)
            {
                var otherActiveTrip = await _unitOfWork.Trip.Get(
                    t => t.Id != id &&
                         t.Status == TripStatus.InProgress &&
                         t.BusDriver != null &&
                         t.BusDriver.DriverId == busDriver.DriverId,
                    tracked: false
                );

                if (otherActiveTrip != null)
                {
                    return new TripActionResult(TripActionStatus.InvalidState, Message: "Driver already has another trip in progress.");
                }
            }

            trip.Status = TripStatus.InProgress;
            trip.ActualStartTime = DateTime.UtcNow;

            _unitOfWork.Trip.Update(trip);
            _unitOfWork.Save();
            return new TripActionResult(TripActionStatus.Success, trip);
        }

        public async Task<TripActionResult> CancelStartTripAsync(string id, string currentUserId, bool isAdmin)
        {
            var (trip, _, error) = await LoadAndAuthorizeTripAsync(id, currentUserId, isAdmin);
            if (error != null) return error;

            if (trip!.Status != TripStatus.InProgress)
            {
                return new TripActionResult(TripActionStatus.InvalidState, Message: "Only an in-progress trip can have its start cancelled.");
            }

            trip.Status = TripStatus.Scheduled;
            trip.ActualStartTime = null;

            _unitOfWork.Trip.Update(trip);
            _unitOfWork.Save();
            return new TripActionResult(TripActionStatus.Success, trip);
        }

        public async Task<TripActionResult> EndTripAsync(string id, string currentUserId, bool isAdmin)
        {
            var (trip, _, error) = await LoadAndAuthorizeTripAsync(id, currentUserId, isAdmin);
            if (error != null) return error;

            if (trip!.Status != TripStatus.InProgress)
            {
                return new TripActionResult(TripActionStatus.InvalidState, Message: "Only an in-progress trip can be ended.");
            }

            trip.Status = TripStatus.Completed;
            trip.ActualArrivalTime = DateTime.UtcNow;

            _unitOfWork.Trip.Update(trip);
            _unitOfWork.Save();
            return new TripActionResult(TripActionStatus.Success, trip);
        }

        private async Task<(Trip? Trip, BusDriver? BusDriver, TripActionResult? Error)> LoadAndAuthorizeTripAsync(
            string id,
            string currentUserId,
            bool isAdmin)
        {
            // Fetch trip without BusDriver nav prop so _dbSet.Update(trip) does not mark BusDriver as Modified
            var trip = await _unitOfWork.Trip.Get(t => t.Id == id);
            if (trip == null)
            {
                return (null, null, new TripActionResult(TripActionStatus.NotFound, Message: "Trip not found."));
            }

            var busDriver = await _unitOfWork.BusDriver.Get(b => b.Id == trip.BusDriverId, tracked: false);
            if (!isAdmin && busDriver?.DriverId != currentUserId)
            {
                return (null, null, new TripActionResult(TripActionStatus.Forbidden, Message: "You are not assigned to this trip."));
            }

            return (trip, busDriver, null);
        }

        private static List<TripListDto> MapToTripListDtos(IEnumerable<Trip> tripList)
        {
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
    }
}
