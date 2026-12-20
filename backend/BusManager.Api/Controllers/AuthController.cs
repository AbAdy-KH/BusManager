using BusManager.Application.Common.DTOs.Auth;
using BusManager.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BusManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Register(RegisterRequestDto dto)
    {
        var result = await _authService.Register(dto);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        return Ok(new { Message = "User registered successfully." });
    }

    [HttpPost("login")]
    [EnableRateLimiting("AuthLimit")]
    public async Task<ActionResult<TokensResponseDto>> Login(LoginRequestDto dto)
    {
        var result = await _authService.Login(dto);
        if (result == null) return Unauthorized("Unauthorized access");

        return Ok(result);
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("AuthLimit")]
    public async Task<ActionResult<TokensResponseDto>> Refresh(TokenRefreshRequestDto dto)
    {
        var result = await _authService.Refresh(dto);
        if (result == null) return Unauthorized("Unauthorized access");

        return Ok(result);
    }

    [HttpPost("logout")]
    public async Task<ActionResult> Logout(TokenRefreshRequestDto dto)
    {
        bool result = await _authService.Logout(dto);
        if (!result) return BadRequest("Could not log out user.");

        return Ok(new { Message = "User logged out successfully." });
    }
}
