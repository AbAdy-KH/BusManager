using BusManager.Application.Common.Time;
using BusManager.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

public class ApplicationDbContext : IdentityDbContext<User>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Driver> Drivers { get; set; }
    public DbSet<Bus> Buses { get; set; }
    public DbSet<BusDriver> BusesDrivers { get; set; }
    public DbSet<StopPoint> StopPoints { get; set; }
    public DbSet<Route> Routes { get; set; }
    public DbSet<RouteStop> RouteStops { get; set; }
    public DbSet<Trip> Trips { get; set; }
    public DbSet<ServiceCalendar> ServiceCalendars { get; set; }
    public DbSet<CalendarTripTemplate> CalendarTripTemplates { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>().ToTable("Users");
        modelBuilder.Entity<IdentityRole>().ToTable("Roles");
        modelBuilder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");

        modelBuilder.Ignore<IdentityUserClaim<string>>();
        modelBuilder.Ignore<IdentityUserLogin<string>>();
        modelBuilder.Ignore<IdentityRoleClaim<string>>();
        modelBuilder.Ignore<IdentityUserToken<string>>();

        modelBuilder.Entity<RouteStop>()
            .HasKey(rs => new { rs.RouteId, rs.StopPointId });

        modelBuilder.Entity<Trip>()
            .HasOne(t => t.ServiceCalendar)
            .WithMany(c => c.Trips)
            .HasForeignKey(t => t.ServiceCalendarId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<CalendarTripTemplate>()
            .HasOne(ct => ct.ServiceCalendar)
            .WithMany(c => c.Templates)
            .HasForeignKey(ct => ct.ServiceCalendarId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CalendarTripTemplate>()
            .HasOne(ct => ct.Route)
            .WithMany()
            .HasForeignKey(ct => ct.RouteId)
            .OnDelete(DeleteBehavior.SetNull);

        var utcConverter = new ValueConverter<DateTime, DateTime>(
            v => AppTime.ToUtc(v),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue ? AppTime.ToUtc(v.Value) : null,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : null);

        modelBuilder.Entity<Trip>(entity =>
        {
            entity.Property(t => t.ScheduledStartTime).HasConversion(utcConverter);
            entity.Property(t => t.ScheduledArrivalTime).HasConversion(utcConverter);
            entity.Property(t => t.ActualStartTime).HasConversion(nullableUtcConverter);
            entity.Property(t => t.ActualArrivalTime).HasConversion(nullableUtcConverter);
        });

        modelBuilder.Entity<BusDriver>(entity =>
        {
            entity.Property(b => b.CreatedAt).HasConversion(utcConverter);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.RefreshTokenExpiresAt).HasConversion(nullableUtcConverter);
            entity.Property(u => u.RefreshTokenRevokedAt).HasConversion(nullableUtcConverter);
        });

        var stop1Id = "11111111-1111-1111-1111-111111111111";
        var stop2Id = "22222222-2222-2222-2222-222222222222";
        var stop3Id = "33333333-3333-3333-3333-333333333333";

        var route1Id = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

        modelBuilder.Entity<StopPoint>().HasData(
            new StopPoint
            {
                Id = stop1Id,
                Name = "Yarmouk University Gate",
                Address = "Shafiq Irshidat St, Irbid",
                Latitude = 32.537800m,
                Longitude = 35.855100m,
                IsDropPoint = true,
                IsActive = true
            },
            new StopPoint
            {
                Id = stop2Id,
                Name = "Irbid City Center",
                Address = "Al-Hashemi St, Irbid",
                Latitude = 32.555600m,
                Longitude = 35.850000m,
                IsDropPoint = true,
                IsActive = true
            },
            new StopPoint
            {
                Id = stop3Id,
                Name = "Amman Bus Complex",
                Address = "Irbid Bus Station, Irbid",
                Latitude = 32.548500m,
                Longitude = 35.864200m,
                IsDropPoint = false,
                IsActive = true
            }
        );

        modelBuilder.Entity<Route>().HasData(
            new Route
            {
                Id = route1Id,
                Name = "University - City Center",
                Code = "EX-101"
            }
        );

        modelBuilder.Entity<RouteStop>().HasData(
            new RouteStop
            {
                RouteId = route1Id,
                StopPointId = stop1Id,
                SequenceOrder = 1,
                EstimatedMinutesFromStart = 0
            },
            new RouteStop
            {
                RouteId = route1Id,
                StopPointId = stop2Id,
                SequenceOrder = 2,
                EstimatedMinutesFromStart = 10
            },
            new RouteStop
            {
                RouteId = route1Id,
                StopPointId = stop3Id,
                SequenceOrder = 3,
                EstimatedMinutesFromStart = 25
            }
        );
    }
}
