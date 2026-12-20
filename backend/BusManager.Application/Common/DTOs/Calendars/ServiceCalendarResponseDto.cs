using System;

namespace BusManager.Application.Common.DTOs.Calendars;

public record ServiceCalendarResponseDto(
    string Id,
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    bool Sunday,
    bool Monday,
    bool Tuesday,
    bool Wednesday,
    bool Thursday,
    bool Friday,
    bool Saturday,
    bool IsActive
);
