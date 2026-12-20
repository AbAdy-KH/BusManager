using System.ComponentModel.DataAnnotations;

namespace BusManager.Application.Common.DTOs.Routes;

public class RouteRequestDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;
}
