using System.ComponentModel.DataAnnotations;

namespace BusManager.Application.Common.DTOs.Auth;

public class TokenRefreshRequestDto
{
    [Required]
    public string AccessToken { get; set; } = string.Empty;

    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
