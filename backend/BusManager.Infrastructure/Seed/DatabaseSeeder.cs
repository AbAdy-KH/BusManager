using System;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BusManager.Infrastructure.Seed
{
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;

            var logger = sp.GetService<ILoggerFactory>()?.CreateLogger("DatabaseSeeder");
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = sp.GetRequiredService<UserManager<User>>();
            var db = sp.GetRequiredService<ApplicationDbContext>();

            string[] roles = { "Admin", "Driver", "Student" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            if (!await userManager.Users.AnyAsync())
            {
                var adminUser = new User
                {
                    UserName = "admin@busmanager.local",
                    Email = "admin@busmanager.local",
                    Name = "System Admin",
                    EmailConfirmed = true
                };

                var adminResult = await userManager.CreateAsync(adminUser, "Admin@123");
                if (adminResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
                else
                {
                    logger?.LogWarning(
                        "Failed to seed default Admin user: {Errors}",
                        string.Join("; ", adminResult.Errors.Select(e => e.Description)));
                }

                var sampleDriver = new Driver
                {
                    UserName = "driver@busmanager.local",
                    Email = "driver@busmanager.local",
                    Name = "Ahmad Al-Mansoor",
                    LicenseNumber = "JOR-1001",
                    EmailConfirmed = true
                };

                var driverResult = await userManager.CreateAsync(sampleDriver, "Driver@123");
                if (driverResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(sampleDriver, "Driver");
                }
                else
                {
                    logger?.LogWarning(
                        "Failed to seed sample Driver user: {Errors}",
                        string.Join("; ", driverResult.Errors.Select(e => e.Description)));
                }
            }

            if (!await db.Buses.AnyAsync())
            {
                db.Buses.AddRange(
                    new Bus
                    {
                        Number = 101,
                        PlateNumber = "12-4501",
                        Capacity = 45,
                        IsActive = true
                    },
                    new Bus
                    {
                        Number = 102,
                        PlateNumber = "12-4502",
                        Capacity = 45,
                        IsActive = true
                    }
                );

                await db.SaveChangesAsync();
            }
        }
    }
}
