using System;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Drivers;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Common.Results;
using BusManager.Application.Services.Implementations;
using BusManager.Domain.Entities;
using BusManager.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BusManager.Tests.Services
{
    public class DriverServiceTests
    {
        /// <summary>
        /// Sets up a real SQLite in-memory database wired with ASP.NET Core Identity
        /// (UserManager + RoleManager) so we can test DriverService end-to-end.
        /// </summary>
        private sealed class DriverTestEnv : IDisposable
        {
            private readonly SqliteConnection _connection;
            private readonly ServiceProvider _rootProvider;
            private readonly IServiceScope _scope;

            public ApplicationDbContext Context { get; }
            public UserManager<User> UserManager { get; }
            public DriverService Service { get; }

            public DriverTestEnv()
            {
                _connection = new SqliteConnection("DataSource=:memory:");
                _connection.Open();

                var services = new ServiceCollection();
                services.AddLogging();
                services.AddDbContext<ApplicationDbContext>(opts => opts.UseSqlite(_connection));
                services.AddIdentityCore<User>(options =>
                {
                    options.Password.RequireDigit = true;
                    options.Password.RequiredLength = 6;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireLowercase = false;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

                services.AddScoped<IUnitOfWork, UnitOfWork>();
                services.AddScoped<DriverService>();

                _rootProvider = services.BuildServiceProvider();
                _scope = _rootProvider.CreateScope();

                Context = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                Context.Database.EnsureCreated();

                UserManager = _scope.ServiceProvider.GetRequiredService<UserManager<User>>();
                Service = _scope.ServiceProvider.GetRequiredService<DriverService>();
            }

            public void Dispose()
            {
                _scope.Dispose();
                _rootProvider.Dispose();
                _connection.Dispose();
            }
        }

        [Fact(DisplayName = "TC-DS01: CreateDriver creates a login-ready Driver with password hash and Driver role")]
        public async Task CreateDriver_ValidInput_CreatesAccountWithPasswordAndDriverRole()
        {
            // Arrange
            using var env = new DriverTestEnv();
            var dto = new DriverRequestDto
            {
                Name = "Khaled Al-Zoubi",
                LicenseNumber = "JOR-5001",
                Email = "khaled@busmanager.local",
                PhoneNumber = "0791234567",
                Password = "Driver123"
            };

            // Act
            var result = await env.Service.CreateDriver(dto);

            // Assert
            Assert.Equal(ServiceResultStatus.Success, result.Status);

            var createdUser = await env.UserManager.FindByEmailAsync("khaled@busmanager.local");
            Assert.NotNull(createdUser);
            Assert.IsType<Driver>(createdUser);
            Assert.True(await env.UserManager.CheckPasswordAsync(createdUser, "Driver123"));
            Assert.True(await env.UserManager.IsInRoleAsync(createdUser, "Driver"));
        }

        [Fact(DisplayName = "TC-DS02: CreateDriver rejects duplicate email or duplicate license number")]
        public async Task CreateDriver_WithDuplicateEmailOrLicense_ReturnsConflict()
        {
            // Arrange
            using var env = new DriverTestEnv();
            await env.Service.CreateDriver(new DriverRequestDto
            {
                Name = "First Driver",
                LicenseNumber = "JOR-5001",
                Email = "first@busmanager.local",
                Password = "Driver123"
            });

            // Act
            var dupLicenseResult = await env.Service.CreateDriver(new DriverRequestDto
            {
                Name = "Second Driver",
                LicenseNumber = "JOR-5001",
                Email = "second@busmanager.local",
                Password = "Driver123"
            });

            var dupEmailResult = await env.Service.CreateDriver(new DriverRequestDto
            {
                Name = "Third Driver",
                LicenseNumber = "JOR-5003",
                Email = "first@busmanager.local",
                Password = "Driver123"
            });

            // Assert
            Assert.Equal(ServiceResultStatus.Conflict, dupLicenseResult.Status);
            Assert.Equal(ServiceResultStatus.Conflict, dupEmailResult.Status);
        }

        [Fact(DisplayName = "TC-DS03: DeleteDriver blocks deleting a driver who has bus assignments")]
        public async Task DeleteDriver_WhenLinkedToAssignment_ReturnsConflict()
        {
            // Arrange
            using var env = new DriverTestEnv();
            await env.Service.CreateDriver(new DriverRequestDto
            {
                Name = "Assigned Driver",
                LicenseNumber = "JOR-7777",
                Email = "assigned@busmanager.local",
                Password = "Driver123"
            });

            var createdDriver = await env.UserManager.FindByEmailAsync("assigned@busmanager.local");
            var bus = new Bus
            {
                Number = 105,
                PlateNumber = "12-1050",
                Capacity = 45,
                IsActive = true
            };
            env.Context.Buses.Add(bus);
            env.Context.BusesDrivers.Add(new BusDriver
            {
                BusId = bus.Id,
                DriverId = createdDriver!.Id,
                CreatedAt = DateTime.UtcNow
            });
            env.Context.SaveChanges();

            // Act
            var deleteResult = await env.Service.DeleteDriver(createdDriver.Id);

            // Assert
            Assert.Equal(ServiceResultStatus.Conflict, deleteResult.Status);
            Assert.NotNull(await env.UserManager.FindByIdAsync(createdDriver.Id));
        }
    }
}
