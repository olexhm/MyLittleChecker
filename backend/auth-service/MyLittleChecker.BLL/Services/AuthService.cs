using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MyLittleChecker.BLL.DTOs;
using MyLittleChecker.BLL.Interfaces;
using MyLittleChecker.DAL.Data;
using MyLittleChecker.DAL.Entities;
using MyLittleChecker.Shared.Constants;
using System.Security.Cryptography;

namespace MyLittleChecker.BLL.Services;

public class AuthService : IAuthService
{
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    private readonly AuthDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtService _jwtService;

    public AuthService(
        AuthDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtService jwtService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtService = jwtService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ipAddress = null)
    {
        ApplicationUser user = new ApplicationUser { UserName = request.Email, Email = request.Email };
        await using IDbContextTransaction transaction = await _dbContext.Database.BeginTransactionAsync();

        IdentityResult result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            await AddAuditLogAsync(null, "register_failed", ipAddress);
            await transaction.CommitAsync();
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        IdentityResult roleResult = await _userManager.AddToRoleAsync(user, AuthorizationConstants.UserRole);
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            await AddAuditLogAsync(user.Id, "register_failed_role_assignment", ipAddress);
            throw new InvalidOperationException(string.Join("; ", roleResult.Errors.Select(e => e.Description)));
        }

        await AddAuditLogAsync(user.Id, "register_succeeded", ipAddress);
        await transaction.CommitAsync();

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress = null)
    {
        ApplicationUser? user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            await AddAuditLogAsync(null, "login_failed", ipAddress);
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        SignInResult signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (signInResult.IsLockedOut)
        {
            await AddAuditLogAsync(user.Id, "login_locked_out", ipAddress);
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        if (!signInResult.Succeeded)
        {
            await AddAuditLogAsync(user.Id, "login_failed", ipAddress);
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        AuthResponse response = await CreateAuthResponseAsync(user);
        await AddAuditLogAsync(user.Id, "login_succeeded", ipAddress);

        return response;
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, string? ipAddress = null)
    {
        string tokenHash = RefreshTokenSecurity.HashToken(request.RefreshToken);
        DateTime now = DateTime.UtcNow;
        RefreshToken? storedToken = await _dbContext.RefreshTokens
            .Include(x => x.User)
            .SingleOrDefaultAsync(x => x.TokenHash == tokenHash);

        if (storedToken?.User is null || storedToken.IsRevoked || storedToken.ExpiresAtUtc <= now)
        {
            await AddAuditLogAsync(storedToken?.UserId, "refresh_failed", ipAddress);
            throw new UnauthorizedAccessException("Invalid refresh token.");
        }

        await using IDbContextTransaction transaction = await _dbContext.Database.BeginTransactionAsync();
        int revokedRows = await _dbContext.RefreshTokens
            .Where(x => x.Id == storedToken.Id && !x.IsRevoked && x.ExpiresAtUtc > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsRevoked, true)
                .SetProperty(x => x.RevokedAtUtc, now));

        if (revokedRows != 1)
        {
            await AddAuditLogAsync(storedToken.UserId, "refresh_failed_reuse", ipAddress, saveChangesImmediately: false);
            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
            throw new UnauthorizedAccessException("Invalid refresh token.");
        }

        AuthResponse response = await CreateAuthResponseAsync(storedToken.User, saveChangesImmediately: false);
        await AddAuditLogAsync(storedToken.UserId, "refresh_succeeded", ipAddress, saveChangesImmediately: false);
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return response;
    }

    public async Task LogoutAsync(LogoutRequest request, string? ipAddress = null)
    {
        string tokenHash = RefreshTokenSecurity.HashToken(request.RefreshToken);
        RefreshToken? storedToken = await _dbContext.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == tokenHash);
        if (storedToken is null)
        {
            await AddAuditLogAsync(null, "logout_missing_token", ipAddress);
            return;
        }

        if (!storedToken.IsRevoked)
        {
            DateTime now = DateTime.UtcNow;
            await _dbContext.RefreshTokens
                .Where(x => x.Id == storedToken.Id && !x.IsRevoked)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.IsRevoked, true)
                    .SetProperty(x => x.RevokedAtUtc, now));
        }

        await AddAuditLogAsync(storedToken.UserId, "logout_succeeded", ipAddress);
    }

    private async Task<AuthResponse> CreateAuthResponseAsync(
        ApplicationUser user,
        bool saveChangesImmediately = true)
    {
        (string token, DateTime expiresAtUtc) = await _jwtService.GenerateTokenAsync(user);
        string rawRefreshToken = GenerateRefreshToken();
        RefreshToken refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = RefreshTokenSecurity.HashToken(rawRefreshToken),
            ExpiresAtUtc = DateTime.UtcNow.Add(RefreshTokenLifetime)
        };

        _dbContext.RefreshTokens.Add(refreshToken);
        if (saveChangesImmediately)
        {
            await _dbContext.SaveChangesAsync();
        }

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            RefreshToken = rawRefreshToken,
            RefreshTokenExpiresAtUtc = refreshToken.ExpiresAtUtc
        };
    }

    private async Task AddAuditLogAsync(
        Guid? userId,
        string action,
        string? ipAddress,
        bool saveChangesImmediately = true)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Action = action,
            IpAddress = ipAddress
        });
        if (saveChangesImmediately)
        {
            await _dbContext.SaveChangesAsync();
        }
    }

    private static string GenerateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }
}
