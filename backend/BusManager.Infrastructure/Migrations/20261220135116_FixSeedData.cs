using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BusManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Trips",
                keyColumn: "Id",
                keyValue: "11111111-1111-1111-1111-111111111111");

            migrationBuilder.DeleteData(
                table: "BusesDrivers",
                keyColumn: "Id",
                keyValue: "11111111-1111-1111-1111-111111111111");

            migrationBuilder.UpdateData(
                table: "Routes",
                keyColumn: "Id",
                keyValue: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                column: "Name",
                value: "University - City Center");

            migrationBuilder.UpdateData(
                table: "StopPoints",
                keyColumn: "Id",
                keyValue: "11111111-1111-1111-1111-111111111111",
                columns: new[] { "Address", "Latitude", "Longitude", "Name" },
                values: new object[] { "Shafiq Irshidat St, Irbid", 32.537800m, 35.855100m, "Yarmouk University Gate" });

            migrationBuilder.UpdateData(
                table: "StopPoints",
                keyColumn: "Id",
                keyValue: "22222222-2222-2222-2222-222222222222",
                columns: new[] { "Address", "Latitude", "Longitude", "Name" },
                values: new object[] { "Al-Hashemi St, Irbid", 32.555600m, 35.850000m, "Irbid City Center" });

            migrationBuilder.UpdateData(
                table: "StopPoints",
                keyColumn: "Id",
                keyValue: "33333333-3333-3333-3333-333333333333",
                columns: new[] { "Address", "Latitude", "Longitude", "Name" },
                values: new object[] { "Irbid Bus Station, Irbid", 32.548500m, 35.864200m, "Amman Bus Complex" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "BusesDrivers",
                columns: new[] { "Id", "BusId", "CreatedAt", "DriverId" },
                values: new object[] { "11111111-1111-1111-1111-111111111111", "1", new DateTime(2026, 8, 4, 7, 0, 0, 0, DateTimeKind.Utc), "680955bb-da4e-4f6c-ab8b-f9ce8193fc02" });

            migrationBuilder.UpdateData(
                table: "Routes",
                keyColumn: "Id",
                keyValue: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                column: "Name",
                value: "Downtown Express");

            migrationBuilder.UpdateData(
                table: "StopPoints",
                keyColumn: "Id",
                keyValue: "11111111-1111-1111-1111-111111111111",
                columns: new[] { "Address", "Latitude", "Longitude", "Name" },
                values: new object[] { "123 Main St", 40.712776m, -74.005974m, "Central Station" });

            migrationBuilder.UpdateData(
                table: "StopPoints",
                keyColumn: "Id",
                keyValue: "22222222-2222-2222-2222-222222222222",
                columns: new[] { "Address", "Latitude", "Longitude", "Name" },
                values: new object[] { "456 Market St", 40.713500m, -74.004200m, "City Market" });

            migrationBuilder.UpdateData(
                table: "StopPoints",
                keyColumn: "Id",
                keyValue: "33333333-3333-3333-3333-333333333333",
                columns: new[] { "Address", "Latitude", "Longitude", "Name" },
                values: new object[] { "789 Innovation Way", 40.718900m, -73.998000m, "Tech Park" });

            migrationBuilder.InsertData(
                table: "Trips",
                columns: new[] { "Id", "ActualArrivalTime", "ActualStartTime", "BusDriverId", "Direction", "Notes", "RouteId", "ScheduledArrivalTime", "ScheduledStartTime", "ServiceCalendarId", "Status" },
                values: new object[] { "11111111-1111-1111-1111-111111111111", null, null, "11111111-1111-1111-1111-111111111111", 0, "Afternoon return schedule.", "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa", new DateTime(2026, 8, 4, 13, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 8, 4, 12, 0, 0, 0, DateTimeKind.Utc), null, 0 });
        }
    }
}
