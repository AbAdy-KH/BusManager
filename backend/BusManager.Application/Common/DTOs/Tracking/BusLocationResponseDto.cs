using System;

namespace BusManager.Application.Common.DTOs.Tracking;

public record BusLocationResponseDto(
    string BusId,
    int? BusNumber,
    string? PlateNumber,
    string? DriverName,
    double Latitude,
    double Longitude,
    DateTime TimestampUtc
);
