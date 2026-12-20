using System.ComponentModel.DataAnnotations;

namespace BusManager.Application.Common.DTOs.Stops;

public class StopPointRequestDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Address { get; set; }

    [Required]
    [Range(-90, 90, ErrorMessage = "Latitude must be between -90 and 90.")]
    public decimal Latitude { get; set; }

    [Required]
    [Range(-180, 180, ErrorMessage = "Longitude must be between -180 and 180.")]
    public decimal Longitude { get; set; }

    public bool IsDropPoint { get; set; } = true;

    public bool IsActive { get; set; } = true;
}
