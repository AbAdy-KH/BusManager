using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Routes;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Results;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Implementations;

public class RouteStopService : IRouteStopService
{
    private readonly IUnitOfWork _unitOfWork;

    public RouteStopService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<RouteStopResponseDto>> GetAllRouteStops(string? routeId = null)
    {
        Expression<Func<RouteStop, bool>>? filter = null;
        if (!string.IsNullOrEmpty(routeId))
        {
            filter = rs => rs.RouteId == routeId;
        }

        var items = await _unitOfWork.RouteStop.GetAll(filter, "Route,StopPoint");

        return items
            .OrderBy(rs => rs.Route?.Name ?? string.Empty)
            .ThenBy(rs => rs.SequenceOrder)
            .Select(MapToResponseDto)
            .ToList();
    }

    public async Task<IEnumerable<RouteStopResponseDto>> GetStopsByRouteId(string routeId)
    {
        return await GetAllRouteStops(routeId);
    }

    public async Task<RouteStopResponseDto?> GetRouteStop(string routeId, string stopPointId)
    {
        var rs = await _unitOfWork.RouteStop.Get(
            x => x.RouteId == routeId && x.StopPointId == stopPointId,
            "Route,StopPoint",
            tracked: false);

        return rs == null ? null : MapToResponseDto(rs);
    }

    public async Task<ServiceResult> AddStopToRoute(RouteStopRequestDto routeStopDto)
    {
        var route = await _unitOfWork.Route.Get(r => r.Id == routeStopDto.RouteId, tracked: false);
        if (route == null)
            return ServiceResult.FailNotFound("Referenced route was not found.");

        var stop = await _unitOfWork.Stop.Get(s => s.Id == routeStopDto.StopPointId, tracked: false);
        if (stop == null)
            return ServiceResult.FailNotFound("Referenced stop point was not found.");

        var existing = await _unitOfWork.RouteStop.Get(
            rs => rs.RouteId == routeStopDto.RouteId && rs.StopPointId == routeStopDto.StopPointId,
            tracked: false);
        if (existing != null)
            return ServiceResult.FailConflict("This stop point is already assigned to the selected route.");

        var routeStop = new RouteStop
        {
            RouteId = routeStopDto.RouteId,
            StopPointId = routeStopDto.StopPointId,
            SequenceOrder = routeStopDto.SequenceOrder,
            EstimatedMinutesFromStart = routeStopDto.EstimatedMinutesFromStart
        };

        _unitOfWork.RouteStop.Add(routeStop);
        _unitOfWork.Save();
        return ServiceResult.Ok("Stop added to route successfully.");
    }

    public async Task<ServiceResult<RouteStopResponseDto>> UpdateRouteStop(
        string routeId,
        string stopPointId,
        RouteStopRequestDto routeStopDto)
    {
        var existing = await _unitOfWork.RouteStop.Get(
            rs => rs.RouteId == routeId && rs.StopPointId == stopPointId);
        if (existing == null)
            return ServiceResult<RouteStopResponseDto>.FailNotFound("Route stop not found.");

        existing.SequenceOrder = routeStopDto.SequenceOrder;
        existing.EstimatedMinutesFromStart = routeStopDto.EstimatedMinutesFromStart;

        _unitOfWork.RouteStop.Update(existing);
        _unitOfWork.Save();

        var reloaded = await GetRouteStop(routeId, stopPointId);
        return ServiceResult<RouteStopResponseDto>.Ok(reloaded ?? MapToResponseDto(existing));
    }

    public async Task<ServiceResult> RemoveStopFromRoute(string routeId, string stopPointId)
    {
        var existing = await _unitOfWork.RouteStop.Get(
            rs => rs.RouteId == routeId && rs.StopPointId == stopPointId);
        if (existing == null)
            return ServiceResult.FailNotFound("Route stop not found.");

        _unitOfWork.RouteStop.Delete(existing);
        _unitOfWork.Save();
        return ServiceResult.Ok("Stop removed from route successfully.");
    }

    private static RouteStopResponseDto MapToResponseDto(RouteStop rs) => new(
        rs.RouteId,
        rs.Route?.Name,
        rs.Route?.Code,
        rs.StopPointId,
        rs.StopPoint?.Name,
        rs.StopPoint?.Address,
        rs.StopPoint?.Latitude ?? 0m,
        rs.StopPoint?.Longitude ?? 0m,
        rs.SequenceOrder,
        rs.EstimatedMinutesFromStart
    );
}
