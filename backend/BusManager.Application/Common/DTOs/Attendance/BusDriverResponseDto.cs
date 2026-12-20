using System;

namespace BusManager.Application.Common.DTOs.Attendance;

public record BusDriverResponseDto(
    string Id,
    string BusId,
    int? BusNumber,
    string? PlateNumber,
    string DriverId,
    string? DriverName,
    string? LicenseNumber,
    DateTime CreatedAt
);
