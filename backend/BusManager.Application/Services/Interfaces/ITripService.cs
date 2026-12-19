using BusManager.Application.Common.DTOs;
using BusManager.Domain.Entities;

namespace BusManager.Application.Services.Interfaces
{
    public interface ITripService
    {
        Task<IEnumerable<TripListDto>> GetTripsList(DateTime? date = null);
        Task<IEnumerable<TripListDto>> GetMyTripsAsync(string driverId, DateTime? date = null);
        Task<Trip?> GetByIdAsync(string id);
        Task<Trip> CreateAsync(TripDto dto);
        Task<Trip?> UpdateAsync(string id, TripDto dto);
        Task DeleteAsync(string id);
        Task<TripActionResult> StartTripAsync(string id, string currentUserId, bool isAdmin);
        Task<TripActionResult> CancelStartTripAsync(string id, string currentUserId, bool isAdmin);
        Task<TripActionResult> EndTripAsync(string id, string currentUserId, bool isAdmin);
    }
}
