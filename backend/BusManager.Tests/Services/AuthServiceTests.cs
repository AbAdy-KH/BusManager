using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Auth;
using BusManager.Application.Services.Implementations;
using BusManager.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;

namespace BusManager.Tests.Services
{
    public class AuthServiceTests
    {
        [Fact(DisplayName = "TC-U01: Registering an unsupported role (Student) fails without creating a user")]
        public async Task Register_WithUnsupportedRole_ReturnsInvalidRoleFailure()
        {
            // Arrange
            // Mock<T> creates a fake object in memory so we can test AuthService
            // without connecting to a real database or ASP.NET Identity store.
            var userStoreMock = new Mock<IUserStore<User>>();
            var userManagerMock = new Mock<UserManager<User>>(
                userStoreMock.Object,
                null!, null!, null!, null!, null!, null!, null!, null!);

            var roleStoreMock = new Mock<IRoleStore<IdentityRole>>();
            var roleManagerMock = new Mock<RoleManager<IdentityRole>>(
                roleStoreMock.Object,
                null!, null!, null!, null!);

            var configMock = new Mock<IConfiguration>();

            var service = new AuthService(
                userManagerMock.Object,
                roleManagerMock.Object,
                configMock.Object);

            var dto = new RegisterRequestDto
            {
                Email = "student@busmanager.local",
                Password = "Password@123",
                Name = "Sara Student",
                PhoneNumber = "0790000000",
                Role = UserRole.Student,
                LicenseNumber = null
            };

            // Act
            var result = await service.Register(dto);

            // Assert
            Assert.False(result.Succeeded);
            Assert.Contains(result.Errors, e => e.Code == "InvalidRole");

            // Verify ensures CreateAsync was NEVER called when the role is invalid.
            userManagerMock.Verify(
                m => m.CreateAsync(It.IsAny<User>(), It.IsAny<string>()),
                Times.Never);
        }
    }
}
