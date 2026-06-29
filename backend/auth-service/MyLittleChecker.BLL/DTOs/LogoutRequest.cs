using System.ComponentModel.DataAnnotations;

namespace MyLittleChecker.BLL.DTOs;

public record LogoutRequest([Required] string RefreshToken);
