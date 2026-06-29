using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Moq;
using MyLittleChecker.BLL.DTOs;
using MyLittleChecker.BLL.Services;
using MyLittleChecker.DAL.Entities;
using MyLittleChecker.Shared.Constants;

namespace MyLittleChecker.Tests;

public class AuthSecurityTests
{
    [Fact]
    public void HashToken_ReturnsStableHashWithoutRawToken()
    {
        const string rawToken = "raw-refresh-token";

        string firstHash = RefreshTokenSecurity.HashToken(rawToken);
        string secondHash = RefreshTokenSecurity.HashToken(rawToken);
        string otherHash = RefreshTokenSecurity.HashToken("other-refresh-token");

        Assert.Equal(firstHash, secondHash);
        Assert.NotEqual(rawToken, firstHash);
        Assert.NotEqual(firstHash, otherHash);
        Assert.Equal(64, firstHash.Length);
    }

    [Fact]
    public void HashToken_ReturnsUppercaseHexDigest()
    {
        string hash = RefreshTokenSecurity.HashToken("raw-refresh-token");

        Assert.Matches("^[0-9A-F]{64}$", hash);
    }

    [Fact]
    public void RefreshToken_DefaultsToActiveTokenWithEmptyHash()
    {
        RefreshToken refreshToken = new RefreshToken();

        Assert.Equal(string.Empty, refreshToken.TokenHash);
        Assert.False(refreshToken.IsRevoked);
        Assert.Null(refreshToken.RevokedAtUtc);
        Assert.True(refreshToken.CreatedAtUtc <= DateTime.UtcNow);
    }

    [Fact]
    public async Task GenerateTokenAsync_UsesStableJwtClaimNames()
    {
        ApplicationUser user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com"
        };
        Mock<UserManager<ApplicationUser>> userManager = CreateUserManager(AuthorizationConstants.UserRole);
        JwtService jwtService = new JwtService(
            Options.Create(new JwtOptions
            {
                Issuer = "issuer",
                Audience = "audience",
                Key = "0123456789abcdef0123456789abcdef",
                ExpireMinutes = 15
            }),
            userManager.Object);

        (string token, DateTime _) = await jwtService.GenerateTokenAsync(user);
        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Contains(jwt.Claims, claim =>
            claim.Type == JwtRegisteredClaimNames.Sub && claim.Value == user.Id.ToString());
        Assert.Contains(jwt.Claims, claim =>
            claim.Type == JwtRegisteredClaimNames.Email && claim.Value == user.Email);
        Assert.Contains(jwt.Claims, claim =>
            claim.Type == AuthorizationConstants.RoleClaimType && claim.Value == AuthorizationConstants.UserRole);
    }

    private static Mock<UserManager<ApplicationUser>> CreateUserManager(params string[] roles)
    {
        Mock<IUserStore<ApplicationUser>> store = new Mock<IUserStore<ApplicationUser>>();
        Mock<UserManager<ApplicationUser>> userManager = new Mock<UserManager<ApplicationUser>>(
            store.Object,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);

        userManager
            .Setup(manager => manager.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(roles);

        return userManager;
    }
}
