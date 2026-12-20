using System;
using System.ComponentModel.DataAnnotations;
using BusManager.Domain.Entities;

namespace BusManager.Application.Common.DTOs.Calendars;

public class CalendarTripTemplateRequestDto
{
    [Required]
    public string ServiceCalendarId { get; set; } = string.Empty;

    public string? RouteId { get; set; }

    [Required]
    public string BusId { get; set; } = string.Empty;

    [Required]
    public string DriverId { get; set; } = string.Empty;

    [Required]
    public TimeSpan DepartureTime { get; set; }

    [Required]
    public TimeSpan ArrivalTime { get; set; }

    public TripDirection Direction { get; set; } = TripDirection.Outbound;

    [MaxLength(500)]
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;
}
