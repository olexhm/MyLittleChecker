namespace MyLittleChecker.Shared.Constants;

public static class AuthorizationConstants
{
    public const string BusinessUserPolicy = "BusinessUser";
    public const string AdminOnlyPolicy = "AdminOnly";
    public const string UserRole = "User";
    public const string AdminRole = "Admin";
    public const string RoleClaimType = "role";

    public static readonly string[] ApplicationRoles = new string[] { UserRole, AdminRole };
}
