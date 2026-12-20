using System.ComponentModel.DataAnnotations;
using BusManager.Domain.Entities;

namespace BusManager.Application.Common.DTOs.Auth;

public class RegisterRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [Required]
    public UserRole Role { get; set; }

    [MaxLength(50)]
    public string? LicenseNumber { get; set; }

    public string? BusId { get; set; }
}
