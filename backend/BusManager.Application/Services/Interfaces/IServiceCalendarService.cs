using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Calendars;
using BusManager.Application.Common.Results;

namespace BusManager.Application.Services.Interfaces;

public interface IServiceCalendarService
{
    Task<IEnumerable<ServiceCalendarResponseDto>> GetAllCalendars();
    Task<ServiceCalendarResponseDto?> GetCalendarById(string id);
    Task<ServiceResult<ServiceCalendarResponseDto>> CreateCalendar(ServiceCalendarRequestDto dto);
    Task<ServiceResult<ServiceCalendarResponseDto>> UpdateCalendar(string id, ServiceCalendarRequestDto dto);
    Task<ServiceResult> DeleteCalendar(string id);
    Task<GenerateCalendarTripsResponseDto> GenerateTripsForDateAsync(string calendarId, DateTime targetDate);
}
