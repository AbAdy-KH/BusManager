using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Calendars;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Results;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations;

public class CalendarTripTemplateService : ICalendarTripTemplateService
{
    private readonly IUnitOfWork _unitOfWork;

    public CalendarTripTemplateService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<CalendarTripTemplateResponseDto>> GetTemplates(string? calendarId = null)
    {
        Expression<Func<CalendarTripTemplate, bool>>? filter = null;
        if (!string.IsNullOrWhiteSpace(calendarId))
        {
            filter = ct => ct.ServiceCalendarId == calendarId;
        }

        var items = await _unitOfWork.CalendarTripTemplate.GetAll(
            filter,
            "ServiceCalendar,Route,Bus,Driver");

        return items
            .OrderBy(ct => ct.DepartureTime)
            .Select(MapToResponseDto)
            .ToList();
    }

    public async Task<CalendarTripTemplateResponseDto?> GetTemplateById(string templateId)
    {
        var ct = await _unitOfWork.CalendarTripTemplate.Get(
            x => x.Id == templateId,
            "ServiceCalendar,Route,Bus,Driver",
            tracked: false);

        return ct == null ? null : MapToResponseDto(ct);
    }

    public async Task<ServiceResult<string>> CreateTemplate(CalendarTripTemplateRequestDto dto)
    {
        var calendar = await _unitOfWork.ServiceCalendar.Get(c => c.Id == dto.ServiceCalendarId, tracked: false);
        if (calendar == null)
            return ServiceResult<string>.FailValidation("Referenced service calendar was not found.");

        var bus = await _unitOfWork.Bus.Get(b => b.Id == dto.BusId, tracked: false);
        if (bus == null)
            return ServiceResult<string>.FailValidation("Referenced bus was not found.");

        var driver = await _unitOfWork.Driver.Get(d => d.Id == dto.DriverId, tracked: false);
        if (driver == null)
            return ServiceResult<string>.FailValidation("Referenced driver was not found.");

        var template = new CalendarTripTemplate
        {
            ServiceCalendarId = dto.ServiceCalendarId,
            RouteId = string.IsNullOrWhiteSpace(dto.RouteId) ? null : dto.RouteId,
            BusId = dto.BusId,
            DriverId = dto.DriverId,
            DepartureTime = dto.DepartureTime,
            ArrivalTime = dto.ArrivalTime,
            Direction = dto.Direction,
            Notes = dto.Notes,
            IsActive = dto.IsActive
        };

        _unitOfWork.CalendarTripTemplate.Add(template);
        _unitOfWork.Save();
        return ServiceResult<string>.Ok(template.Id);
    }

    public async Task<ServiceResult<string>> UpdateTemplate(string templateId, CalendarTripTemplateRequestDto dto)
    {
        var template = await _unitOfWork.CalendarTripTemplate.Get(ct => ct.Id == templateId);
        if (template == null)
            return ServiceResult<string>.FailNotFound("Trip template not found.");

        template.ServiceCalendarId = dto.ServiceCalendarId;
        template.RouteId = string.IsNullOrWhiteSpace(dto.RouteId) ? null : dto.RouteId;
        template.BusId = dto.BusId;
        template.DriverId = dto.DriverId;
        template.DepartureTime = dto.DepartureTime;
        template.ArrivalTime = dto.ArrivalTime;
        template.Direction = dto.Direction;
        template.Notes = dto.Notes;
        template.IsActive = dto.IsActive;

        _unitOfWork.CalendarTripTemplate.Update(template);
        _unitOfWork.Save();
        return ServiceResult<string>.Ok(template.Id);
    }

    public async Task<ServiceResult> DeleteTemplate(string templateId)
    {
        var template = await _unitOfWork.CalendarTripTemplate.Get(ct => ct.Id == templateId);
        if (template == null)
            return ServiceResult.FailNotFound("Trip template not found.");

        _unitOfWork.CalendarTripTemplate.Delete(template);
        _unitOfWork.Save();
        return ServiceResult.Ok("Trip template deleted successfully.");
    }

    private static CalendarTripTemplateResponseDto MapToResponseDto(CalendarTripTemplate ct) => new(
        ct.Id,
        ct.ServiceCalendarId,
        ct.ServiceCalendar?.Name,
        ct.RouteId,
        ct.Route?.Name,
        ct.Route?.Code,
        ct.BusId,
        ct.Bus?.Number,
        ct.Bus?.PlateNumber,
        ct.DriverId,
        ct.Driver?.Name,
        ct.DepartureTime,
        ct.ArrivalTime,
        ct.Direction.ToString(),
        ct.Notes,
        ct.IsActive
    );
}
