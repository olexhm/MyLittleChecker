using MyLittleChecker.BLL.DTOs;

namespace MyLittleChecker.BLL.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ipAddress = null);

    Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress = null);

    Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, string? ipAddress = null);

    Task LogoutAsync(LogoutRequest request, string? ipAddress = null);
}
