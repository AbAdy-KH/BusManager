using System;

namespace BusManager.Application.Common.DTOs
{
    public record DriverLocationInputDto(double Latitude, double Longitude);

    public class BusLocationDto
    {
        public string BusId { get; set; } = string.Empty;
        public int? BusNumber { get; set; }
        public string? PlateNumber { get; set; }
        public string? DriverName { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTime TimestampUtc { get; set; }
    }
}
