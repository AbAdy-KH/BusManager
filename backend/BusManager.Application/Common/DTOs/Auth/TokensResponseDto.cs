namespace BusManager.Application.Common.DTOs.Auth;

public record TokensResponseDto(
    string AccessToken,
    string RefreshToken
);
