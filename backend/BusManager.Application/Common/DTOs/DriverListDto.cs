namespace BusManager.Application.Common.DTOs
{
    public record DriverListDto
    (
        string DriverId,
        string Name,
        string LicenseNumber,
        string? Email = null,
        string? PhoneNumber = null
    );
}
