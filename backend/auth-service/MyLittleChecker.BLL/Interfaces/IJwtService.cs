using MyLittleChecker.DAL.Entities;

namespace MyLittleChecker.BLL.Interfaces;

public interface IJwtService
{
    Task<(string Token, DateTime ExpiresAtUtc)> GenerateTokenAsync(ApplicationUser user);
}
