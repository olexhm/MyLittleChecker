using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using MyLittleChecker.BLL.DTOs;
using MyLittleChecker.BLL.Interfaces;
using MyLittleChecker.BLL.Services;
using MyLittleChecker.DAL.Data;
using MyLittleChecker.DAL.Entities;
using MyLittleChecker.Shared.Constants;
using Scalar.AspNetCore;
using JwtRegisteredClaimNames = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames;
using OpenTelemetry.Metrics;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
AddSwarmSecretConfiguration(builder.Configuration);

builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? new string[] { "http://localhost:8081" };
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
    {
        string remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        string path = httpContext.Request.Path.Value ?? "/";
        string partitionKey = $"{remoteIp}:{path}";
        int permitLimit = path.EndsWith("/login", StringComparison.OrdinalIgnoreCase) ? 5 : 20;

        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        });
    });
});

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtConstants.SectionName));
JwtOptions jwtOptions = builder.Configuration.GetSection(JwtConstants.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT configuration is missing.");

if (Encoding.UTF8.GetByteCount(jwtOptions.Key) < 32)
{
    throw new InvalidOperationException("JWT key must be at least 32 bytes for HS256.");
}

builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AuthDbContext>()
    .AddSignInManager();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = AuthorizationConstants.RoleClaimType
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationConstants.BusinessUserPolicy, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole(AuthorizationConstants.UserRole, AuthorizationConstants.AdminRole);
    });
});

builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddPrometheusExporter());

WebApplication app = builder.Build();

await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
{
    AuthDbContext dbContext = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    await dbContext.Database.MigrateAsync();

    RoleManager<IdentityRole<Guid>> roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    foreach (string roleName in AuthorizationConstants.ApplicationRoles)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            IdentityResult roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            if (!roleResult.Succeeded)
            {
                string errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Failed to seed role '{roleName}': {errors}");
            }
        }
    }

    UserManager<ApplicationUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    if (app.Environment.IsDevelopment())
    {
        await SeedDevelopmentUserAsync(
            userManager,
            email: "test.user@example.com",
            password: "User123!",
            roles: new[] { AuthorizationConstants.UserRole });

        await SeedDevelopmentUserAsync(
            userManager,
            email: "test.admin@example.com",
            password: "Admin123!",
            roles: new[] { AuthorizationConstants.AdminRole });
    }

    List<ApplicationUser> usersWithoutRoles = await dbContext.Users
        .Where(user => !dbContext.UserRoles.Any(userRole => userRole.UserId == user.Id))
        .ToListAsync();

    foreach (ApplicationUser user in usersWithoutRoles)
    {
        IdentityResult roleResult = await userManager.AddToRoleAsync(user, AuthorizationConstants.UserRole);
        if (!roleResult.Succeeded)
        {
            string errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Failed to assign default role to '{user.Id}': {errors}");
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.Title = "MyLittleChecker Auth API");
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers().RequireRateLimiting("auth");

app.MapPrometheusScrapingEndpoint();

app.Run();

static void AddSwarmSecretConfiguration(ConfigurationManager configuration)
{
    Dictionary<string, string?> values = new();

    string? jwtKeyFile = configuration["JWT_KEY_FILE"];
    if (!string.IsNullOrWhiteSpace(jwtKeyFile))
    {
        values["Jwt:Key"] = ReadSecretFile(jwtKeyFile, "JWT_KEY_FILE");
    }

    string? dbPasswordFile = configuration["DB_PASSWORD_FILE"];
    bool hasDbSwarmConfig =
        !string.IsNullOrWhiteSpace(configuration["DB_HOST"]) ||
        !string.IsNullOrWhiteSpace(configuration["DB_PORT"]) ||
        !string.IsNullOrWhiteSpace(configuration["DB_NAME"]) ||
        !string.IsNullOrWhiteSpace(configuration["DB_USER"]) ||
        !string.IsNullOrWhiteSpace(dbPasswordFile);

    if (hasDbSwarmConfig)
    {
        string dbPassword = ReadSecretFile(
            RequireConfiguration(configuration, "DB_PASSWORD_FILE"),
            "DB_PASSWORD_FILE");

        NpgsqlConnectionStringBuilder connectionString = new()
        {
            Host = RequireConfiguration(configuration, "DB_HOST"),
            Port = int.Parse(RequireConfiguration(configuration, "DB_PORT")),
            Database = RequireConfiguration(configuration, "DB_NAME"),
            Username = RequireConfiguration(configuration, "DB_USER"),
            Password = dbPassword
        };

        values["ConnectionStrings:DefaultConnection"] = connectionString.ConnectionString;
    }

    if (values.Count > 0)
    {
        configuration.AddInMemoryCollection(values);
    }
}

static string RequireConfiguration(IConfiguration configuration, string key)
{
    string? value = configuration[key];
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"{key} must be set when Docker secret configuration is used.");
    }

    return value;
}

static string ReadSecretFile(string path, string configurationKey)
{
    if (!File.Exists(path))
    {
        throw new InvalidOperationException($"{configurationKey} points to missing secret file '{path}'.");
    }

    string value = File.ReadAllText(path).TrimEnd('\r', '\n');
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"{configurationKey} points to an empty secret file '{path}'.");
    }

    return value;
}

static async Task SeedDevelopmentUserAsync(
    UserManager<ApplicationUser> userManager,
    string email,
    string password,
    IReadOnlyCollection<string> roles)
{
    ApplicationUser? user = await userManager.FindByEmailAsync(email);
    if (user is null)
    {
        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        IdentityResult createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            string errors = string.Join("; ", createResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Failed to seed development user '{email}': {errors}");
        }
    }

    foreach (string role in roles)
    {
        if (await userManager.IsInRoleAsync(user, role))
        {
            continue;
        }

        IdentityResult roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            string errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Failed to add role '{role}' to development user '{email}': {errors}");
        }
    }
}
