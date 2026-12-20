using System;
using System.ComponentModel.DataAnnotations;
using BusManager.Domain.Entities;

namespace BusManager.Application.Common.DTOs.Trips;

public class TripRequestDto
{
    [Required]
    public string BusDriverId { get; set; } = string.Empty;

    public string? RouteId { get; set; }

    public string? ServiceCalendarId { get; set; }

    [Required]
    public DateTime ScheduledStartTime { get; set; }

    [Required]
    public DateTime ScheduledArrivalTime { get; set; }

    public TripDirection Direction { get; set; } = TripDirection.Outbound;

    [MaxLength(500)]
    public string? Notes { get; set; }
}
