using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Trips;
using BusManager.Application.Common.Results;

namespace BusManager.Application.Services.Interfaces;

public interface ITripService
{
    Task<IEnumerable<TripResponseDto>> GetTripsList(DateTime? date = null);
    Task<IEnumerable<TripResponseDto>> GetMyTripsAsync(string driverId, DateTime? date = null);
    Task<TripDetailResponseDto?> GetByIdAsync(string id);
    Task<TripDetailResponseDto> CreateAsync(TripRequestDto dto);
    Task<ServiceResult<TripDetailResponseDto>> UpdateAsync(string id, TripRequestDto dto);
    Task<ServiceResult> DeleteAsync(string id);
    Task<ServiceResult<TripDetailResponseDto>> StartTripAsync(string id, string currentUserId, bool isAdmin);
    Task<ServiceResult<TripDetailResponseDto>> CancelStartTripAsync(string id, string currentUserId, bool isAdmin);
    Task<ServiceResult<TripDetailResponseDto>> EndTripAsync(string id, string currentUserId, bool isAdmin);
}
