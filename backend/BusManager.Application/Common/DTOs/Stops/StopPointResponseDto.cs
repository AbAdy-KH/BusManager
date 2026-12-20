namespace BusManager.Application.Common.DTOs.Stops;

public record StopPointResponseDto(
    string Id,
    string Name,
    string? Address,
    decimal Latitude,
    decimal Longitude,
    bool IsDropPoint,
    bool IsActive
);
