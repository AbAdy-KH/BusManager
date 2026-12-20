using System;

namespace BusManager.Application.Common.DTOs.Trips;

public record TripResponseDto(
    string TripId,
    string? DriverName,
    int? BusNumber,
    string? RouteId,
    string? RouteName,
    string Status,
    DateTime ScheduledStartTime,
    DateTime ScheduledArrivalTime,
    string Direction,
    DateTime? ActualStartTime = null,
    DateTime? ActualArrivalTime = null,
    string? ServiceCalendarId = null,
    string? ServiceCalendarName = null
);
