using System;
using BusManager.Domain.Entities;
using Route = BusManager.Domain.Entities.Route;

namespace BusManager.Tests.Helpers
{
    /// <summary>
    /// Simple helper methods to insert test records (buses, drivers, trips, etc.)
    /// during the Arrange step of a test.
    /// </summary>
    public static class TestDataBuilder
    {
        public static Bus AddBus(TestDb db, int number = 101, string plateNumber = "12-4501")
        {
            var bus = new Bus
            {
                Number = number,
                PlateNumber = plateNumber,
                Capacity = 45,
                IsActive = true
            };

            db.Context.Buses.Add(bus);
            db.Context.SaveChanges();
            db.ClearTracker();
            return bus;
        }

        public static Driver AddDriver(
            TestDb db,
            string name = "Ahmad Driver",
            string? email = null,
            string licenseNumber = "JOR-1001")
        {
            // Generate a unique email automatically if the test does not pass one,
            // because Identity requires UserName and Email to be unique.
            var resolvedEmail = email ?? $"driver-{Guid.NewGuid():N}@busmanager.local";
            var normalized = resolvedEmail.ToUpperInvariant();

            var driver = new Driver
            {
                Name = name,
                UserName = resolvedEmail,
                NormalizedUserName = normalized,
                Email = resolvedEmail,
                NormalizedEmail = normalized,
                EmailConfirmed = true,
                LicenseNumber = licenseNumber
            };

            db.Context.Drivers.Add(driver);
            db.Context.SaveChanges();
            db.ClearTracker();
            return driver;
        }

        public static Route AddRoute(TestDb db, string name = "University Line", string code = "U-101")
        {
            var route = new Route
            {
                Name = name,
                Code = code
            };

            db.Context.Routes.Add(route);
            db.Context.SaveChanges();
            db.ClearTracker();
            return route;
        }

        public static BusDriver AddAssignment(TestDb db, Bus bus, Driver driver, DateTime createdAtUtc)
        {
            // Set only foreign-key IDs (BusId, DriverId) instead of navigation properties
            // so EF Core does not try to re-insert Bus or Driver after ClearTracker().
            var assignment = new BusDriver
            {
                BusId = bus.Id,
                DriverId = driver.Id,
                CreatedAt = createdAtUtc
            };

            db.Context.BusesDrivers.Add(assignment);
            db.Context.SaveChanges();
            db.ClearTracker();
            return assignment;
        }

        public static Trip AddTrip(
            TestDb db,
            BusDriver assignment,
            DateTime scheduledStartUtc,
            DateTime scheduledArrivalUtc,
            TripStatus status = TripStatus.Scheduled,
            Route? route = null,
            TripDirection direction = TripDirection.Outbound)
        {
            var trip = new Trip
            {
                BusDriverId = assignment.Id,
                RouteId = route?.Id,
                Status = status,
                ScheduledStartTime = scheduledStartUtc,
                ScheduledArrivalTime = scheduledArrivalUtc,
                ActualStartTime = status == TripStatus.InProgress ? scheduledStartUtc : null,
                Direction = direction
            };

            db.Context.Trips.Add(trip);
            db.Context.SaveChanges();
            db.ClearTracker();
            return trip;
        }

        public static ServiceCalendar AddCalendar(
            TestDb db,
            DateTime startDate,
            DateTime endDate,
            bool isActive = true,
            string name = "Regular Semester")
        {
            var calendar = new ServiceCalendar
            {
                Name = name,
                StartDate = startDate.Date,
                EndDate = endDate.Date,
                IsActive = isActive
            };

            db.Context.ServiceCalendars.Add(calendar);
            db.Context.SaveChanges();
            db.ClearTracker();
            return calendar;
        }

        public static CalendarTripTemplate AddTemplate(
            TestDb db,
            ServiceCalendar calendar,
            Bus bus,
            Driver driver,
            TimeSpan departureTime,
            TimeSpan arrivalTime,
            Route? route = null,
            bool isActive = true,
            TripDirection direction = TripDirection.Outbound)
        {
            var template = new CalendarTripTemplate
            {
                ServiceCalendarId = calendar.Id,
                BusId = bus.Id,
                DriverId = driver.Id,
                RouteId = route?.Id,
                DepartureTime = departureTime,
                ArrivalTime = arrivalTime,
                Direction = direction,
                IsActive = isActive
            };

            db.Context.CalendarTripTemplates.Add(template);
            db.Context.SaveChanges();
            db.ClearTracker();
            return template;
        }
    }
}
