using System;
using System.ComponentModel.DataAnnotations;

namespace BusManager.Application.Common.DTOs.Attendance;

public class BusDriverRequestDto
{
    [Required]
    public string BusId { get; set; } = string.Empty;

    [Required]
    public string DriverId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
