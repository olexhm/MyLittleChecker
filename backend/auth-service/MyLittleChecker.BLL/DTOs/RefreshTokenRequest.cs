using System.ComponentModel.DataAnnotations;

namespace MyLittleChecker.BLL.DTOs;

public record RefreshTokenRequest([Required] string RefreshToken);
