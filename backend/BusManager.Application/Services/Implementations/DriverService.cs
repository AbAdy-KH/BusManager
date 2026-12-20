using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BusManager.Application.Common.DTOs;
using BusManager.Application.Common.Interfaces;
using BusManager.Application.Services.Interfaces;
using BusManager.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BusManager.Application.Services.Implementations
{
    public class DriverService : IDriverService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public DriverService(
            IUnitOfWork unitOfWork,
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IEnumerable<DriverListDto>> GetAllDrivers()
        {
            var drivers = await _unitOfWork.Driver.GetAll(null);

            return drivers
                .Select(driver => new DriverListDto(
                    driver.Id,
                    driver.Name,
                    driver.LicenseNumber,
                    driver.Email,
                    driver.PhoneNumber))
                .ToList();
        }

        public async Task<DriverDto?> GetDriverById(string id)
        {
            var driver = await _unitOfWork.Driver.Get(d => d.Id == id, tracked: false);
            if (driver == null) return null;

            return new DriverDto
            {
                Name = driver.Name,
                LicenseNumber = driver.LicenseNumber,
                PhoneNumber = driver.PhoneNumber,
                Email = driver.Email
            };
        }

        public async Task<ServiceResult> CreateDriver(DriverDto driverDto)
        {
            if (string.IsNullOrWhiteSpace(driverDto.Name))
                return ServiceResult.FailValidation("Driver name is required.");

            if (string.IsNullOrWhiteSpace(driverDto.LicenseNumber))
                return ServiceResult.FailValidation("License number is required.");

            if (string.IsNullOrWhiteSpace(driverDto.Email))
                return ServiceResult.FailValidation("Driver email is required.");

            if (string.IsNullOrWhiteSpace(driverDto.Password))
                return ServiceResult.FailValidation("Password is required when creating a driver.");

            var name = driverDto.Name.Trim();
            var license = driverDto.LicenseNumber.Trim();
            var email = driverDto.Email.Trim();
            var phone = string.IsNullOrWhiteSpace(driverDto.PhoneNumber) ? null : driverDto.PhoneNumber.Trim();

            var duplicateLicense = await _unitOfWork.Driver.Get(d => d.LicenseNumber == license, tracked: false);
            if (duplicateLicense != null)
            {
                return ServiceResult.FailConflict($"License number '{license}' is already registered to another driver.");
            }

            var duplicateEmail = await _userManager.FindByEmailAsync(email);
            if (duplicateEmail != null)
            {
                return ServiceResult.FailConflict($"Email '{email}' is already in use.");
            } 

            var driver = new Driver
            {
                Name = name,
                LicenseNumber = license,
                PhoneNumber = phone,
                Email = email,
                UserName = email,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(driver, driverDto.Password);
            if (!createResult.Succeeded)
            {
                return ServiceResult.FailValidation(FormatIdentityErrors(createResult));
            }

            await EnsureDriverRoleMembershipAsync(driver);
            return ServiceResult.Ok("Driver created successfully.");
        }

        public async Task<ServiceResult> UpdateDriver(string id, DriverDto driverDto)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user is not Driver driver)
            {
                return ServiceResult.FailNotFound("Driver not found.");
            }

            if (string.IsNullOrWhiteSpace(driverDto.Name))
                return ServiceResult.FailValidation("Driver name is required.");

            if (string.IsNullOrWhiteSpace(driverDto.LicenseNumber))
                return ServiceResult.FailValidation("License number is required.");

            if (string.IsNullOrWhiteSpace(driverDto.Email))
                return ServiceResult.FailValidation("Driver email is required.");

            var name = driverDto.Name.Trim();
            var license = driverDto.LicenseNumber.Trim();
            var email = driverDto.Email.Trim();
            var phone = string.IsNullOrWhiteSpace(driverDto.PhoneNumber) ? null : driverDto.PhoneNumber.Trim();

            var duplicateLicense = await _unitOfWork.Driver.Get(
                d => d.Id != id && d.LicenseNumber == license,
                tracked: false);
            if (duplicateLicense != null)
            {
                return ServiceResult.FailConflict($"License number '{license}' is already registered to another driver.");
            }

            var existingByEmail = await _userManager.FindByEmailAsync(email);
            if (existingByEmail != null && existingByEmail.Id != id)
            {
                return ServiceResult.FailConflict($"Email '{email}' is already in use.");
            }

            driver.Name = name;
            driver.LicenseNumber = license;
            driver.PhoneNumber = phone;
            driver.Email = email;
            driver.UserName = email;

            if (!string.IsNullOrWhiteSpace(driverDto.Password))
            {
                foreach (var validator in _userManager.PasswordValidators)
                {
                    var pwdCheck = await validator.ValidateAsync(_userManager, driver, driverDto.Password);
                    if (!pwdCheck.Succeeded)
                    {
                        return ServiceResult.FailValidation(FormatIdentityErrors(pwdCheck));
                    }
                }

                driver.PasswordHash = _userManager.PasswordHasher.HashPassword(driver, driverDto.Password);
                driver.SecurityStamp = Guid.NewGuid().ToString();
            }

            var updateResult = await _userManager.UpdateAsync(driver);
            if (!updateResult.Succeeded)
            {
                return ServiceResult.FailValidation(FormatIdentityErrors(updateResult));
            }

            await EnsureDriverRoleMembershipAsync(driver);
            return ServiceResult.Ok("Driver updated successfully.");
        }

        public async Task<ServiceResult> DeleteDriver(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user is not Driver driver)
            {
                return ServiceResult.FailNotFound("Driver not found.");
            }

            var hasAssignment = await _unitOfWork.BusDriver.Get(b => b.DriverId == id, tracked: false);
            var hasTemplate = await _unitOfWork.CalendarTripTemplate.Get(ct => ct.DriverId == id, tracked: false);
            if (hasAssignment != null || hasTemplate != null)
            {
                return ServiceResult.FailConflict(
                    "Cannot delete this driver because they are linked to attendance records or recurring trip templates.");
            }

            var deleteResult = await _userManager.DeleteAsync(driver);
            if (!deleteResult.Succeeded)
            {
                return ServiceResult.FailValidation(FormatIdentityErrors(deleteResult));
            }

            return ServiceResult.Ok("Driver deleted successfully.");
        }

        private async Task EnsureDriverRoleMembershipAsync(Driver driver)
        {
            if (!await _roleManager.RoleExistsAsync("Driver"))
            {
                await _roleManager.CreateAsync(new IdentityRole("Driver"));
            }

            if (!await _userManager.IsInRoleAsync(driver, "Driver"))
            {
                await _userManager.AddToRoleAsync(driver, "Driver");
            }
        }

        private static string FormatIdentityErrors(IdentityResult result) =>
            string.Join(" ", result.Errors.Select(e => e.Description));
    }
}
