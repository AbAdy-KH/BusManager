using BusManager.Domain.Entities;

namespace BusManager.Application.Common.DTOs
{
    public enum TripActionStatus
    {
        Success,
        NotFound,
        Forbidden,
        InvalidState
    }

    public record TripActionResult(
        TripActionStatus Status,
        Trip? Trip = null,
        string? Message = null
    );
}
