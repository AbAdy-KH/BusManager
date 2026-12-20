using System.ComponentModel.DataAnnotations;

namespace BusManager.Application.Common.DTOs.Buses;

public class BusRequestDto
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Bus number must be greater than 0.")]
    public int Number { get; set; }

    [Required]
    [MaxLength(50)]
    public string PlateNumber { get; set; } = string.Empty;

    [Required]
    [Range(1, 300, ErrorMessage = "Capacity must be between 1 and 300.")]
    public int Capacity { get; set; }

    public bool IsActive { get; set; } = true;
}
