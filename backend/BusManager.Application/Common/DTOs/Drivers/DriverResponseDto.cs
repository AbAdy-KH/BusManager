namespace BusManager.Application.Common.DTOs.Drivers;

public record DriverResponseDto(
    string DriverId,
    string Name,
    string LicenseNumber,
    string? Email = null,
    string? PhoneNumber = null
);
