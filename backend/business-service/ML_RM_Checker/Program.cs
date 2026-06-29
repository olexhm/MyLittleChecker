using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ML_RM_Checker.BLL.Services;
using ML_RM_Checker.BLL.Services.Interfaces;
using ML_RM_Checker.DAL.DataBase.Context;
using ML_RM_Checker.DAL.Repositories;
using ML_RM_Checker.DAL.Repositories.Interfaces;
using ML_RM_Checker.MiddleWare;
using MyLittleChecker.Shared.Constants;
using Npgsql;
using Scalar.AspNetCore;
using JwtRegisteredClaimNames = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames;
using OpenTelemetry.Metrics;

var builder = WebApplication.CreateBuilder(args);
AddSwarmSecretConfiguration(builder.Configuration);

builder.Services.AddCors(builder =>
{
    builder.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddDbContext<MlRmCheckerContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.MigrationsAssembly("ML_RM_Checker.DAL")));

builder.Services.AddScoped<IRMSSRepository, RMSSRepository>();
builder.Services.AddScoped<IOldRMSSRepository, OldRMSSRepository>();
builder.Services.AddScoped<IRawMatBatchRepository, RawMatBatchRepository>();

builder.Services.AddScoped<IRMSSService, RMSSService>();
builder.Services.AddScoped<IOldRMSSService, OldRMSSService>();
builder.Services.AddScoped<IRawMatBatchService, RawMatBatchService>();

JwtOptions jwtOptions = builder.Configuration.GetSection(JwtConstants.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT configuration is missing.");

if (Encoding.UTF8.GetByteCount(jwtOptions.Key) < 32)
{
    throw new InvalidOperationException("JWT key must be at least 32 bytes for HS256.");
}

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

    options.AddPolicy(AuthorizationConstants.AdminOnlyPolicy, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole(AuthorizationConstants.AdminRole);
    });
});

builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddPrometheusExporter());

var app = builder.Build();

await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
{
    MlRmCheckerContext dbContext = scope.ServiceProvider.GetRequiredService<MlRmCheckerContext>();
    await dbContext.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.UseHttpsRedirection();
}

app.UseCors();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<ExceptionMiddleWare>();

app.MapControllers();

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

internal sealed class JwtOptions
{
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string Key { get; init; } = string.Empty;
}
