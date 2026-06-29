namespace MyLittleChecker.BLL.DTOs;

public class AuthResponse
{
    public Guid UserId { get; init; }

    public string Email { get; init; } = string.Empty;

    public string? AccessToken { get; init; }

    public DateTime? ExpiresAtUtc { get; init; }

    public string? RefreshToken { get; init; }

    public DateTime? RefreshTokenExpiresAtUtc { get; init; }
}
