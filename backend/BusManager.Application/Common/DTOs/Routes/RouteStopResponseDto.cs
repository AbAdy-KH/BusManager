namespace BusManager.Application.Common.DTOs.Routes;

public record RouteStopResponseDto(
    string RouteId,
    string? RouteName,
    string? RouteCode,
    string StopPointId,
    string? StopPointName,
    string? StopPointAddress,
    decimal StopPointLatitude,
    decimal StopPointLongitude,
    int SequenceOrder,
    int? EstimatedMinutesFromStart
);
