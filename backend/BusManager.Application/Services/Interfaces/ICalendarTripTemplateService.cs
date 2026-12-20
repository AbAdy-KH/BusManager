using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Calendars;
using BusManager.Application.Common.Results;

namespace BusManager.Application.Services.Interfaces;

public interface ICalendarTripTemplateService
{
    Task<IEnumerable<CalendarTripTemplateResponseDto>> GetTemplates(string? calendarId = null);
    Task<CalendarTripTemplateResponseDto?> GetTemplateById(string templateId);
    Task<ServiceResult<string>> CreateTemplate(CalendarTripTemplateRequestDto dto);
    Task<ServiceResult<string>> UpdateTemplate(string templateId, CalendarTripTemplateRequestDto dto);
    Task<ServiceResult> DeleteTemplate(string templateId);
}
