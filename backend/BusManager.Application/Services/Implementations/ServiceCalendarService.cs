using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Calendars;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Results;
using BusManager.Application.Common.Time;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations;

public class ServiceCalendarService : IServiceCalendarService
{
    private readonly IUnitOfWork _unitOfWork;

    public ServiceCalendarService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<ServiceCalendarResponseDto>> GetAllCalendars()
    {
        var calendars = await _unitOfWork.ServiceCalendar.GetAll();
        return calendars.Select(MapToResponseDto).ToList();
    }

    public async Task<ServiceCalendarResponseDto?> GetCalendarById(string id)
    {
        var calendar = await _unitOfWork.ServiceCalendar.Get(c => c.Id == id, tracked: false);
        return calendar == null ? null : MapToResponseDto(calendar);
    }

    public async Task<ServiceResult<ServiceCalendarResponseDto>> CreateCalendar(ServiceCalendarRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return ServiceResult<ServiceCalendarResponseDto>.FailValidation("Calendar name is required.");
        }

        if (dto.EndDate.Date < dto.StartDate.Date)
        {
            return ServiceResult<ServiceCalendarResponseDto>.FailValidation("EndDate must be on or after StartDate.");
        }

        var calendar = new ServiceCalendar
        {
            Name = dto.Name.Trim(),
            StartDate = dto.StartDate.Date,
            EndDate = dto.EndDate.Date,
            Sunday = dto.Sunday,
            Monday = dto.Monday,
            Tuesday = dto.Tuesday,
            Wednesday = dto.Wednesday,
            Thursday = dto.Thursday,
            Friday = dto.Friday,
            Saturday = dto.Saturday,
            IsActive = dto.IsActive
        };

        _unitOfWork.ServiceCalendar.Add(calendar);
        _unitOfWork.Save();
        return ServiceResult<ServiceCalendarResponseDto>.Ok(MapToResponseDto(calendar));
    }

    public async Task<ServiceResult<ServiceCalendarResponseDto>> UpdateCalendar(string id, ServiceCalendarRequestDto dto)
    {
        var calendar = await _unitOfWork.ServiceCalendar.Get(c => c.Id == id);
        if (calendar == null)
        {
            return ServiceResult<ServiceCalendarResponseDto>.FailNotFound("Service calendar not found.");
        }

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return ServiceResult<ServiceCalendarResponseDto>.FailValidation("Calendar name is required.");
        }

        if (dto.EndDate.Date < dto.StartDate.Date)
        {
            return ServiceResult<ServiceCalendarResponseDto>.FailValidation("EndDate must be on or after StartDate.");
        }

        calendar.Name = dto.Name.Trim();
        calendar.StartDate = dto.StartDate.Date;
        calendar.EndDate = dto.EndDate.Date;
        calendar.Sunday = dto.Sunday;
        calendar.Monday = dto.Monday;
        calendar.Tuesday = dto.Tuesday;
        calendar.Wednesday = dto.Wednesday;
        calendar.Thursday = dto.Thursday;
        calendar.Friday = dto.Friday;
        calendar.Saturday = dto.Saturday;
        calendar.IsActive = dto.IsActive;

        _unitOfWork.ServiceCalendar.Update(calendar);
        _unitOfWork.Save();
        return ServiceResult<ServiceCalendarResponseDto>.Ok(MapToResponseDto(calendar));
    }

    public async Task<ServiceResult> DeleteCalendar(string id)
    {
        var calendar = await _unitOfWork.ServiceCalendar.Get(c => c.Id == id);
        if (calendar == null)
        {
            return ServiceResult.FailNotFound("Service calendar not found.");
        }

        var linkedTrips = await _unitOfWork.Trip.GetAll(t => t.ServiceCalendarId == id);
        foreach (var trip in linkedTrips)
        {
            trip.ServiceCalendarId = null;
            _unitOfWork.Trip.Update(trip);
        }

        _unitOfWork.ServiceCalendar.Delete(calendar);
        _unitOfWork.Save();
        return ServiceResult.Ok("Service calendar deleted successfully.");
    }

    public async Task<GenerateCalendarTripsResponseDto> GenerateTripsForDateAsync(string calendarId, DateTime targetDate)
    {
        var calendar = await _unitOfWork.ServiceCalendar.Get(c => c.Id == calendarId, tracked: false);
        if (calendar == null)
        {
            return new GenerateCalendarTripsResponseDto(false, "Service calendar not found.", 0, 0, 0);
        }

        var targetDay = targetDate.Date;

        if (!calendar.RunsOnDate(targetDay))
        {
            return new GenerateCalendarTripsResponseDto(
                false,
                $"Calendar '{calendar.Name}' does not operate on {targetDay:yyyy-MM-dd} ({targetDay.DayOfWeek}).",
                0, 0, 0);
        }

        var templates = (await _unitOfWork.CalendarTripTemplate.GetAll(
            ct => ct.ServiceCalendarId == calendarId && ct.IsActive
        )).OrderBy(ct => ct.DepartureTime).ToList();

        if (templates.Count == 0)
        {
            return new GenerateCalendarTripsResponseDto(
                false,
                $"No active trip templates are configured in calendar '{calendar.Name}'.",
                0, 0, 0);
        }

        var (startUtc, endUtc) = AppTime.GetUtcRangeForLocalDate(targetDay);

        var targetAssignments = (await _unitOfWork.BusDriver.GetAll(
            b => b.CreatedAt >= startUtc && b.CreatedAt < endUtc
        )).ToList();

        var existingTargetTrips = (await _unitOfWork.Trip.GetAll(
            t => t.ScheduledStartTime >= startUtc && t.ScheduledStartTime < endUtc,
            "BusDriver"
        )).ToList();

        int generatedTrips = 0;
        int skippedTrips = 0;
        int createdAssignments = 0;

        foreach (var tpl in templates)
        {
            var startTime = AppTime.LocalDateAndTimeToUtc(targetDay, tpl.DepartureTime);
            var arrivalTime = tpl.ArrivalTime >= tpl.DepartureTime
                ? AppTime.LocalDateAndTimeToUtc(targetDay, tpl.ArrivalTime)
                : AppTime.LocalDateAndTimeToUtc(targetDay.AddDays(1), tpl.ArrivalTime);

            bool duplicateExists = existingTargetTrips.Any(t =>
                t.RouteId == tpl.RouteId &&
                t.Direction == tpl.Direction &&
                t.ScheduledStartTime == startTime &&
                t.BusDriver != null &&
                t.BusDriver.DriverId == tpl.DriverId &&
                t.BusDriver.BusId == tpl.BusId);

            if (duplicateExists)
            {
                skippedTrips++;
                continue;
            }

            var assignment = targetAssignments.FirstOrDefault(
                a => a.DriverId == tpl.DriverId && a.BusId == tpl.BusId);

            if (assignment == null)
            {
                assignment = new BusDriver
                {
                    DriverId = tpl.DriverId,
                    BusId = tpl.BusId,
                    CreatedAt = AppTime.LocalDateAndTimeToUtc(targetDay, TimeSpan.FromHours(6))
                };
                _unitOfWork.BusDriver.Add(assignment);
                targetAssignments.Add(assignment);
                createdAssignments++;
            }

            var newTrip = new Trip
            {
                BusDriverId = assignment.Id,
                RouteId = tpl.RouteId,
                ServiceCalendarId = calendarId,
                ScheduledStartTime = startTime,
                ScheduledArrivalTime = arrivalTime,
                Direction = tpl.Direction,
                Notes = tpl.Notes,
                Status = TripStatus.Scheduled
            };

            _unitOfWork.Trip.Add(newTrip);
            generatedTrips++;
        }

        if (generatedTrips > 0 || createdAssignments > 0)
        {
            _unitOfWork.Save();
        }

        return new GenerateCalendarTripsResponseDto(
            true,
            $"Generated {generatedTrips} trip(s) from '{calendar.Name}' for {targetDay:yyyy-MM-dd}.",
            generatedTrips,
            skippedTrips,
            createdAssignments);
    }

    private static ServiceCalendarResponseDto MapToResponseDto(ServiceCalendar c) => new(
        c.Id,
        c.Name,
        c.StartDate,
        c.EndDate,
        c.Sunday,
        c.Monday,
        c.Tuesday,
        c.Wednesday,
        c.Thursday,
        c.Friday,
        c.Saturday,
        c.IsActive
    );
}
