namespace BusManager.Application.Common.DTOs.Calendars;

public record GenerateCalendarTripsResponseDto(
    bool Success,
    string Message,
    int GeneratedTripsCount,
    int SkippedTripsCount,
    int CreatedAssignmentsCount
);
