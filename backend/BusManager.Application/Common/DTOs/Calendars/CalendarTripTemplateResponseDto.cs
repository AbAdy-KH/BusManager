using System;

namespace BusManager.Application.Common.DTOs.Calendars;

public record CalendarTripTemplateResponseDto(
    string Id,
    string ServiceCalendarId,
    string? ServiceCalendarName,
    string? RouteId,
    string? RouteName,
    string? RouteCode,
    string BusId,
    int? BusNumber,
    string? PlateNumber,
    string DriverId,
    string? DriverName,
    TimeSpan DepartureTime,
    TimeSpan ArrivalTime,
    string Direction,
    string? Notes,
    bool IsActive
);
