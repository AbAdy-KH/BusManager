using System;

namespace BusManager.Application.Common.DTOs.Trips;

public record TripDetailResponseDto(
    string Id,
    string BusDriverId,
    string? DriverId,
    string? RouteId,
    string? ServiceCalendarId,
    string Status,
    DateTime ScheduledStartTime,
    DateTime ScheduledArrivalTime,
    DateTime? ActualStartTime,
    DateTime? ActualArrivalTime,
    string Direction,
    string? Notes
);
