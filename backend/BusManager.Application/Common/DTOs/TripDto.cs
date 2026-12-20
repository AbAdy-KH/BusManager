using System;
using BusManager.Domain.Entities;

namespace BusManager.Application.Common.DTOs
{
    public record TripDto
    (
        string BusDriverId,
        string? RouteId,
        DateTime ScheduledStartTime,
        DateTime ScheduledArrivalTime,
        TripDirection Direction, // 0 = Outbound, 1 = Inbound
        string? Notes,
        string? ServiceCalendarId = null
    );

    public record TripDetailDto
    (
        string Id,
        string BusDriverId,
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
}
