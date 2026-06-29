using System.ComponentModel.DataAnnotations;

namespace MyLittleChecker.BLL.DTOs;

public record RegisterRequest(
    [Required, EmailAddress] string Email,

    [ Required, MinLength(8)] string Password);
