using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyLittleChecker.Shared.Constants;

namespace MyLittleChecker.Auth.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    [HttpGet("me")]
    [Authorize(Policy = AuthorizationConstants.BusinessUserPolicy)]
    public ActionResult<object> Me()
    {
        string? userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        string? email = User.FindFirst(JwtRegisteredClaimNames.Email)?.Value;
        string[] roles = User.FindAll(AuthorizationConstants.RoleClaimType)
            .Concat(User.FindAll(ClaimTypes.Role))
            .Select(claim => claim.Value)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(role => role)
            .ToArray();

        return Ok(new
        {
            userId,
            email,
            roles
        });
    }
}
