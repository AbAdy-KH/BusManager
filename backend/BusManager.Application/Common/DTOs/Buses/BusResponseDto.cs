namespace BusManager.Application.Common.DTOs.Buses;

public record BusResponseDto(
    string Id,
    int Number,
    string PlateNumber,
    int Capacity,
    bool IsActive
);
