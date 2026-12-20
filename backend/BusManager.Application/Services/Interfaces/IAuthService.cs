using System.Threading.Tasks;
using BusManager.Application.Common.DTOs.Auth;
using Microsoft.AspNetCore.Identity;

namespace BusManager.Application.Services.Interfaces;

public interface IAuthService
{
    Task<IdentityResult> Register(RegisterRequestDto dto);
    Task<TokensResponseDto?> Login(LoginRequestDto dto);
    Task<TokensResponseDto?> Refresh(TokenRefreshRequestDto dto);
    Task<bool> Logout(TokenRefreshRequestDto dto);
}
