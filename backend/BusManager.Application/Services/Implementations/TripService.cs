using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Trips;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Results;
using BusManager.Application.Common.Time;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations;

public class TripService : ITripService
{
    private readonly IUnitOfWork _unitOfWork;

    public TripService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<TripResponseDto>> GetTripsList(DateTime? date = null)
    {
        Expression<Func<Trip, bool>>? filter = null;
        if (date != null)
        {
            var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(date.Value);
            filter = t => t.ScheduledStartTime >= startUtc && t.ScheduledStartTime < endUtc;
        }

        var tripList = await _unitOfWork.Trip.GetAll(
            filter,
            "BusDriver, BusDriver.Driver, BusDriver.Bus, Route, ServiceCalendar");

        return tripList.Select(MapToResponseDto).ToList();
    }

    public async Task<IEnumerable<TripResponseDto>> GetMyTripsAsync(string driverId, DateTime? date = null)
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
            "BusDriver, BusDriver.Driver, BusDriver.Bus, Route, ServiceCalendar");

        return tripList.Select(MapToResponseDto).ToList();
    }

    public async Task<TripDetailResponseDto?> GetByIdAsync(string id)
    {
        var trip = await _unitOfWork.Trip.Get(t => t.Id == id, "BusDriver", tracked: false);
        return trip == null ? null : MapToDetailDto(trip, trip.BusDriver?.DriverId);
    }

    public async Task<TripDetailResponseDto> CreateAsync(TripRequestDto dto)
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
        return MapToDetailDto(trip, null);
    }

    public async Task<ServiceResult<TripDetailResponseDto>> UpdateAsync(string id, TripRequestDto dto)
    {
        var trip = await _unitOfWork.Trip.Get(t => t.Id == id);
        if (trip == null)
        {
            return ServiceResult<TripDetailResponseDto>.FailNotFound("Trip not found.");
        }

        trip.BusDriverId = dto.BusDriverId;
        trip.RouteId = string.IsNullOrWhiteSpace(dto.RouteId) ? null : dto.RouteId;
        trip.ServiceCalendarId = string.IsNullOrWhiteSpace(dto.ServiceCalendarId) ? null : dto.ServiceCalendarId;
        trip.ScheduledStartTime = AppTime.ToUtc(dto.ScheduledStartTime);
        trip.ScheduledArrivalTime = AppTime.ToUtc(dto.ScheduledArrivalTime);
        trip.Direction = dto.Direction;
        trip.Notes = dto.Notes;

        _unitOfWork.Trip.Update(trip);
        _unitOfWork.Save();
        return ServiceResult<TripDetailResponseDto>.Ok(MapToDetailDto(trip, null), "Trip updated successfully.");
    }

    public async Task<ServiceResult> DeleteAsync(string id)
    {
        var trip = await _unitOfWork.Trip.Get(t => t.Id == id);
        if (trip == null)
        {
            return ServiceResult.FailNotFound("Trip not found.");
        }

        _unitOfWork.Trip.Delete(trip);
        _unitOfWork.Save();
        return ServiceResult.Ok("Trip deleted successfully.");
    }

    public async Task<ServiceResult<TripDetailResponseDto>> StartTripAsync(string id, string currentUserId, bool isAdmin)
    {
        var (trip, busDriver, error) = await LoadAndAuthorizeTripAsync(id, currentUserId, isAdmin);
        if (error != null) return error;

        if (trip!.Status != TripStatus.Scheduled)
        {
            return ServiceResult<TripDetailResponseDto>.FailValidation("Only scheduled trips can be started.");
        }

        if (busDriver != null)
        {
            var otherActiveTrip = await _unitOfWork.Trip.Get(
                t => t.Id != id &&
                     t.Status == TripStatus.InProgress &&
                     t.BusDriver != null &&
                     t.BusDriver.DriverId == busDriver.DriverId,
                tracked: false);

            if (otherActiveTrip != null)
            {
                return ServiceResult<TripDetailResponseDto>.FailValidation("Driver already has another trip in progress.");
            }
        }

        trip.Status = TripStatus.InProgress;
        trip.ActualStartTime = DateTime.UtcNow;

        _unitOfWork.Trip.Update(trip);
        _unitOfWork.Save();
        return ServiceResult<TripDetailResponseDto>.Ok(MapToDetailDto(trip, busDriver?.DriverId));
    }

    public async Task<ServiceResult<TripDetailResponseDto>> CancelStartTripAsync(string id, string currentUserId, bool isAdmin)
    {
        var (trip, busDriver, error) = await LoadAndAuthorizeTripAsync(id, currentUserId, isAdmin);
        if (error != null) return error;

        if (trip!.Status != TripStatus.InProgress)
        {
            return ServiceResult<TripDetailResponseDto>.FailValidation(
                "Only an in-progress trip can have its start cancelled.");
        }

        trip.Status = TripStatus.Scheduled;
        trip.ActualStartTime = null;

        _unitOfWork.Trip.Update(trip);
        _unitOfWork.Save();
        return ServiceResult<TripDetailResponseDto>.Ok(MapToDetailDto(trip, busDriver?.DriverId));
    }

    public async Task<ServiceResult<TripDetailResponseDto>> EndTripAsync(string id, string currentUserId, bool isAdmin)
    {
        var (trip, busDriver, error) = await LoadAndAuthorizeTripAsync(id, currentUserId, isAdmin);
        if (error != null) return error;

        if (trip!.Status != TripStatus.InProgress)
        {
            return ServiceResult<TripDetailResponseDto>.FailValidation("Only an in-progress trip can be ended.");
        }

        trip.Status = TripStatus.Completed;
        trip.ActualArrivalTime = DateTime.UtcNow;

        _unitOfWork.Trip.Update(trip);
        _unitOfWork.Save();
        return ServiceResult<TripDetailResponseDto>.Ok(MapToDetailDto(trip, busDriver?.DriverId));
    }

    private async Task<(Trip? Trip, BusDriver? BusDriver, ServiceResult<TripDetailResponseDto>? Error)>
        LoadAndAuthorizeTripAsync(string id, string currentUserId, bool isAdmin)
    {
        var trip = await _unitOfWork.Trip.Get(t => t.Id == id);
        if (trip == null)
        {
            return (null, null, ServiceResult<TripDetailResponseDto>.FailNotFound("Trip not found."));
        }

        var busDriver = await _unitOfWork.BusDriver.Get(b => b.Id == trip.BusDriverId, tracked: false);
        if (!isAdmin && busDriver?.DriverId != currentUserId)
        {
            return (null, null, ServiceResult<TripDetailResponseDto>.FailForbidden("You are not assigned to this trip."));
        }

        return (trip, busDriver, null);
    }

    private static TripResponseDto MapToResponseDto(Trip trip) => new(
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
    );

    private static TripDetailResponseDto MapToDetailDto(Trip t, string? driverId) => new(
        t.Id,
        t.BusDriverId,
        driverId,
        t.RouteId,
        t.ServiceCalendarId,
        t.Status.ToString(),
        t.ScheduledStartTime,
        t.ScheduledArrivalTime,
        t.ActualStartTime,
        t.ActualArrivalTime,
        t.Direction.ToString(),
        t.Notes
    );
}
