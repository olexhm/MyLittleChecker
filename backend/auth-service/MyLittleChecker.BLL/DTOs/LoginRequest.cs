using System.ComponentModel.DataAnnotations;

namespace MyLittleChecker.BLL.DTOs;

public record LoginRequest(
    [Required, EmailAddress] string Email,

    [Required] string Password);
