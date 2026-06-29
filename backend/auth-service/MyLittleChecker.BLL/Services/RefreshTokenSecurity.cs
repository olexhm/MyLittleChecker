using System.Security.Cryptography;
using System.Text;

namespace MyLittleChecker.BLL.Services;

public static class RefreshTokenSecurity
{
    public static string HashToken(string refreshToken)
    {
        byte[] tokenBytes = Encoding.UTF8.GetBytes(refreshToken);
        byte[] hashBytes = SHA256.HashData(tokenBytes);
        return Convert.ToHexString(hashBytes);
    }
}
