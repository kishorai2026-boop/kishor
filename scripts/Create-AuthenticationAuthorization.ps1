$ErrorActionPreference = "Stop"

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$applicationRoot = Join-Path $repoRoot "backend\src\Noviq.Rtg.Application"
$infrastructureRoot = Join-Path $repoRoot "backend\src\Noviq.Rtg.Infrastructure"
$apiRoot = Join-Path $repoRoot "backend\src\Noviq.Rtg.Api"

function Write-Utf8SourceFile {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Content
    )

    New-Item -ItemType Directory -Path (Split-Path $Path -Parent) -Force | Out-Null
    [System.IO.File]::WriteAllText(
        $Path,
        $Content.TrimStart(),
        [System.Text.UTF8Encoding]::new($false)
    )
    Write-Host "Created: $Path"
}

Write-Utf8SourceFile (Join-Path $applicationRoot "Authentication\LoginCommand.cs") @'
namespace Noviq.Rtg.Application.Authentication;

public sealed record LoginCommand(
    string UserName,
    string Password);
'@

Write-Utf8SourceFile (Join-Path $applicationRoot "Authentication\LoginResult.cs") @'
namespace Noviq.Rtg.Application.Authentication;

public sealed record LoginResult(
    bool Succeeded,
    string? AccessToken,
    DateTimeOffset? ExpiresAtUtc,
    CurrentUser? User,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static LoginResult Success(
        string accessToken,
        DateTimeOffset expiresAtUtc,
        CurrentUser user) =>
        new(true, accessToken, expiresAtUtc, user, null, null);

    public static LoginResult Failure(
        string errorCode,
        string errorMessage) =>
        new(false, null, null, null, errorCode, errorMessage);
}
'@

Write-Utf8SourceFile (Join-Path $applicationRoot "Authentication\CurrentUser.cs") @'
namespace Noviq.Rtg.Application.Authentication;

public sealed record CurrentUser(
    Guid Id,
    string UserName,
    string DisplayName,
    string? Email,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);
'@

Write-Utf8SourceFile (Join-Path $applicationRoot "Authentication\IPasswordHasher.cs") @'
namespace Noviq.Rtg.Application.Authentication;

public interface IPasswordHasher
{
    string HashPassword(string password);

    bool VerifyPassword(
        string password,
        string passwordHash);
}
'@

Write-Utf8SourceFile (Join-Path $applicationRoot "Authentication\ITokenService.cs") @'
namespace Noviq.Rtg.Application.Authentication;

public interface ITokenService
{
    TokenResult CreateAccessToken(CurrentUser user);
}

public sealed record TokenResult(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc);
'@

Write-Utf8SourceFile (Join-Path $infrastructureRoot "Authentication\AuthenticationService.cs") @'
using Microsoft.EntityFrameworkCore;
using Noviq.Rtg.Infrastructure.Persistence;

namespace Noviq.Rtg.Application.Authentication;

public sealed class AuthenticationService
{
    private const int MaximumFailedLoginAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly RtgDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthenticationService(
        RtgDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<LoginResult> LoginAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserName) ||
            string.IsNullOrWhiteSpace(command.Password))
        {
            return LoginResult.Failure(
                "invalid_credentials",
                "User name and password are required.");
        }

        var normalizedUserName =
            command.UserName.Trim().ToUpperInvariant();

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(
                candidate =>
                    candidate.NormalizedUserName == normalizedUserName,
                cancellationToken);

        if (user is null || user.IsDeleted || !user.IsActive)
        {
            return LoginResult.Failure(
                "invalid_credentials",
                "The supplied credentials are invalid.");
        }

        var now = DateTimeOffset.UtcNow;

        if (user.LockedUntilUtc.HasValue &&
            user.LockedUntilUtc.Value > now)
        {
            return LoginResult.Failure(
                "account_locked",
                "The account is temporarily locked.");
        }

        if (!_passwordHasher.VerifyPassword(
                command.Password,
                user.PasswordHash))
        {
            user.RecordFailedLogin(
                MaximumFailedLoginAttempts,
                LockoutDuration,
                now);

            await _dbContext.SaveChangesAsync(cancellationToken);

            return LoginResult.Failure(
                "invalid_credentials",
                "The supplied credentials are invalid.");
        }

        user.RecordSuccessfulLogin(now);

        var roles = await (
            from userRole in _dbContext.UserRoles
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            where userRole.UserId == user.Id &&
                  role.IsActive &&
                  !role.IsDeleted
            select role.Name)
            .Distinct()
            .OrderBy(value => value)
            .ToArrayAsync(cancellationToken);

        var permissions = await (
            from userRole in _dbContext.UserRoles
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions
                on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions
                on rolePermission.PermissionId equals permission.Id
            where userRole.UserId == user.Id &&
                  role.IsActive &&
                  !role.IsDeleted
            select permission.Name)
            .Distinct()
            .OrderBy(value => value)
            .ToArrayAsync(cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var currentUser = new CurrentUser(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.Email,
            roles,
            permissions);

        var token = _tokenService.CreateAccessToken(currentUser);

        return LoginResult.Success(
            token.AccessToken,
            token.ExpiresAtUtc,
            currentUser);
    }
}
'@

Write-Utf8SourceFile (Join-Path $infrastructureRoot "Authentication\JwtOptions.cs") @'
namespace Noviq.Rtg.Infrastructure.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SigningKey { get; init; } = string.Empty;
    public int AccessTokenMinutes { get; init; } = 30;
    public int ClockSkewSeconds { get; init; } = 30;
}
'@

Write-Utf8SourceFile (Join-Path $infrastructureRoot "Authentication\PasswordHasher.cs") @'
using System.Security.Cryptography;
using Noviq.Rtg.Application.Authentication;

namespace Noviq.Rtg.Infrastructure.Authentication;

public sealed class PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int IterationCount = 210_000;
    private const string AlgorithmName = "PBKDF2-SHA256";

    public string HashPassword(string password)
    {
        ValidatePassword(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);

        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            IterationCount,
            HashAlgorithmName.SHA256,
            HashSize);

        return string.Join(
            '$',
            AlgorithmName,
            IterationCount,
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public bool VerifyPassword(
        string password,
        string passwordHash)
    {
        if (string.IsNullOrEmpty(password) ||
            string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }

        var parts = passwordHash.Split('$');

        if (parts.Length != 4 ||
            !string.Equals(parts[0], AlgorithmName, StringComparison.Ordinal) ||
            !int.TryParse(parts[1], out var iterations) ||
            iterations <= 0)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);

            var actual = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expected.Length);

            return CryptographicOperations.FixedTimeEquals(
                actual,
                expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < 12 ||
            password.Length > 256)
        {
            throw new ArgumentException(
                "Password length must be between 12 and 256 characters.",
                nameof(password));
        }
    }
}
'@

Write-Utf8SourceFile (Join-Path $infrastructureRoot "Authentication\JwtTokenService.cs") @'
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Noviq.Rtg.Application.Authentication;

namespace Noviq.Rtg.Infrastructure.Authentication;

public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _credentials;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;

        _credentials = new SigningCredentials(
            new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_options.SigningKey)),
            SecurityAlgorithms.HmacSha256);
    }

    public TokenResult CreateAccessToken(CurrentUser user)
    {
        var issuedAtUtc = DateTimeOffset.UtcNow;
        var expiresAtUtc = issuedAtUtc.AddMinutes(
            _options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.UserName),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        }

        claims.AddRange(
            user.Roles.Select(
                value => new Claim(ClaimTypes.Role, value)));

        claims.AddRange(
            user.Permissions.Select(
                value => new Claim("permission", value)));

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: issuedAtUtc.UtcDateTime,
            expires: expiresAtUtc.UtcDateTime,
            signingCredentials: _credentials);

        return new TokenResult(
            new JwtSecurityTokenHandler().WriteToken(token),
            expiresAtUtc);
    }
}
'@

Write-Utf8SourceFile (Join-Path $infrastructureRoot "Authentication\AuthenticationExtensions.cs") @'
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Noviq.Rtg.Application.Authentication;

namespace Noviq.Rtg.Infrastructure.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddRtgAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Issuer),
                "JWT issuer is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Audience),
                "JWT audience is required.")
            .Validate(
                options =>
                    !string.IsNullOrWhiteSpace(options.SigningKey) &&
                    Encoding.UTF8.GetByteCount(options.SigningKey) >= 32,
                "JWT signing key must contain at least 32 UTF-8 bytes.")
            .Validate(
                options => options.AccessTokenMinutes > 0,
                "JWT access-token lifetime must be greater than zero.")
            .ValidateOnStart();

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<AuthenticationService>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(
                (serviceProvider, options) =>
                {
                    var jwt = serviceProvider
                        .GetRequiredService<IOptions<JwtOptions>>()
                        .Value;

                    options.MapInboundClaims = false;
                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = jwt.Issuer,
                            ValidateAudience = true,
                            ValidAudience = jwt.Audience,
                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey =
                                new SymmetricSecurityKey(
                                    Encoding.UTF8.GetBytes(jwt.SigningKey)),
                            ValidateLifetime = true,
                            ClockSkew = TimeSpan.FromSeconds(
                                jwt.ClockSkewSeconds),
                            NameClaimType = ClaimTypes.Name,
                            RoleClaimType = ClaimTypes.Role
                        };
                });

        services.AddAuthorization();

        return services;
    }
}
'@

Write-Utf8SourceFile (Join-Path $infrastructureRoot "Persistence\SecuritySeedOptions.cs") @'
namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class SecuritySeedOptions
{
    public const string SectionName = "SecuritySeed";

    public bool Enabled { get; init; }
    public string AdminUserName { get; init; } = "admin";
    public string AdminDisplayName { get; init; } = "System Administrator";
    public string? AdminEmail { get; init; }
    public string AdminPassword { get; init; } = string.Empty;
}
'@

Write-Utf8SourceFile (Join-Path $infrastructureRoot "Persistence\SecuritySeeder.cs") @'
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Noviq.Rtg.Application.Authentication;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class SecuritySeeder
{
    private static readonly string[] PermissionNames =
    [
        "users.read",
        "users.manage",
        "roles.read",
        "roles.manage",
        "rundowns.read",
        "rundowns.manage",
        "news.read",
        "news.manage",
        "graphics.read",
        "graphics.manage",
        "playout.read",
        "playout.control",
        "channels.read",
        "channels.manage",
        "media.read",
        "media.manage",
        "audit.read",
        "system.admin"
    ];

    private readonly RtgDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly SecuritySeedOptions _options;
    private readonly ILogger<SecuritySeeder> _logger;

    public SecuritySeeder(
        RtgDbContext dbContext,
        IPasswordHasher passwordHasher,
        IOptions<SecuritySeedOptions> options,
        ILogger<SecuritySeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _options = options.Value;
        _logger = logger;
    }

    public async Task SeedAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Security seeding is disabled.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.AdminPassword))
        {
            throw new InvalidOperationException(
                "SecuritySeed:AdminPassword is required when seeding is enabled.");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var permissions = new List<Permission>();

        foreach (var name in PermissionNames)
        {
            var permission = await _dbContext.Permissions
                .SingleOrDefaultAsync(
                    entity => entity.Name == name,
                    cancellationToken);

            if (permission is null)
            {
                permission = new Permission(
                    name,
                    name,
                    $"Permission for {name}.");

                _dbContext.Permissions.Add(permission);
            }

            permissions.Add(permission);
        }

        var role = await _dbContext.Roles
            .SingleOrDefaultAsync(
                entity => entity.Name == "administrator",
                cancellationToken);

        if (role is null)
        {
            role = new Role(
                "administrator",
                "Administrator",
                "Full system administration role.",
                isSystemRole: true);

            _dbContext.Roles.Add(role);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var assignedPermissionIds =
            await _dbContext.RolePermissions
                .Where(entity => entity.RoleId == role.Id)
                .Select(entity => entity.PermissionId)
                .ToHashSetAsync(cancellationToken);

        foreach (var permission in permissions)
        {
            if (!assignedPermissionIds.Contains(permission.Id))
            {
                _dbContext.RolePermissions.Add(
                    new RolePermission(
                        role.Id,
                        permission.Id,
                        DateTimeOffset.UtcNow,
                        null));
            }
        }

        var normalizedUserName =
            _options.AdminUserName.Trim().ToUpperInvariant();

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(
                entity =>
                    entity.NormalizedUserName == normalizedUserName,
                cancellationToken);

        if (user is null)
        {
            user = new User(
                _options.AdminUserName,
                _options.AdminDisplayName,
                _options.AdminEmail,
                _passwordHasher.HashPassword(
                    _options.AdminPassword),
               

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var assigned = await _dbContext.UserRoles.AnyAsync(
            entity =>
                entity.UserId == user.Id &&
                entity.RoleId == role.Id,
            cancellationToken);

        if (!assigned)
        {
            _dbContext.UserRoles.Add(
                new UserRole(
                    user.Id,
                    role.Id,
                    DateTimeOffset.UtcNow,
                    null));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Security seeding completed.");
    }
}
'@

Write-Utf8SourceFile (Join-Path $apiRoot "Endpoints\AuthenticationEndpoints.cs") @'
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Noviq.Rtg.Application.Authentication;

namespace Noviq.Rtg.Api.Endpoints;

public static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/auth")
            .WithTags("Authentication");

        group.MapPost("/login", LoginAsync)
            .AllowAnonymous();

        group.MapGet("/me", GetCurrentUser)
            .RequireAuthorization();

        return endpoints;
    }

    private static async Task<
        Results<Ok<LoginResult>, UnauthorizedHttpResult>>
        LoginAsync(
            LoginCommand command,
            AuthenticationService authenticationService,
            CancellationToken cancellationToken)
    {
        var result = await authenticationService.LoginAsync(
            command,
            cancellationToken);

        return result.Succeeded
            ? TypedResults.Ok(result)
            : TypedResults.Unauthorized();
    }

    private static Ok<object> GetCurrentUser(
        ClaimsPrincipal principal)
    {
        return TypedResults.Ok<object>(
            new
            {
                id = principal.FindFirstValue(
                    ClaimTypes.NameIdentifier),
                userName = principal.FindFirstValue(
                    "unique_name"),
                displayName = principal.FindFirstValue(
                    ClaimTypes.Name),
                roles = principal.FindAll(ClaimTypes.Role)
                    .Select(claim => claim.Value)
                    .Distinct()
                    .OrderBy(value => value)
                    .ToArray(),
                permissions = principal.FindAll("permission")
                    .Select(claim => claim.Value)
                    .Distinct()
                    .OrderBy(value => value)
                    .ToArray()
            });
    }
}
'@

Write-Utf8SourceFile (Join-Path $apiRoot "Program.cs") @'
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Noviq.Rtg.Api.Endpoints;
using Noviq.Rtg.Infrastructure;
using Noviq.Rtg.Infrastructure.Authentication;
using Noviq.Rtg.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRtgAuthentication(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.Services.ApplyDatabaseStartupTasksAsync(
    app.Lifetime.ApplicationStopping);

app.UseAuthentication();
app.UseAuthorization();

app.MapGet(
    "/",
    () => Results.Ok(
        new
        {
            service = "Noviq RTG API",
            status = "running"
        }));

app.MapHealthChecks(
    "/health/live",
    new HealthCheckOptions
    {
        Predicate = _ => false
    });

app.MapHealthChecks(
    "/health/ready",
    new HealthCheckOptions
    {
        Predicate = registration =>
            registration.Tags.Contains("ready")
    });

app.MapHealthChecks(
    "/health/database",
    new HealthCheckOptions
    {
        Predicate = registration =>
            registration.Tags.Contains("database")
    });

app.MapAuthenticationEndpoints();

app.Run();
'@

Write-Utf8SourceFile (Join-Path $apiRoot "appsettings.json") @'
{
  "ConnectionStrings": {
    "RtgDatabase": ""
  },
  "Database": {
    "ApplyMigrationsOnStartup": false,
    "CommandTimeoutSeconds": 30,
    "MaxRetryCount": 5,
    "MaxRetryDelaySeconds": 10,
    "EnableDetailedErrors": false,
    "EnableSensitiveDataLogging": false
  },
  "Jwt": {
    "Issuer": "Noviq.Rtg",
    "Audience": "Noviq.Rtg.Client",
    "SigningKey": "",
    "AccessTokenMinutes": 30,
    "ClockSkewSeconds": 30
  },
  "SecuritySeed": {
    "Enabled": false,
    "AdminUserName": "admin",
    "AdminDisplayName": "System Administrator",
    "AdminEmail": null,
    "AdminPassword": ""
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
    }
  },
  "AllowedHosts": "*"
}
'@

Write-Utf8SourceFile (Join-Path $apiRoot "appsettings.Development.json") @'
{
  "ConnectionStrings": {
    "RtgDatabase": "Server=(localdb)\MSSQLLocalDB;Database=NoviqRtg;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
  },
  "Database": {
    "ApplyMigrationsOnStartup": true,
    "CommandTimeoutSeconds": 60,
    "MaxRetryCount": 5,
    "MaxRetryDelaySeconds": 10,
    "EnableDetailedErrors": true,
    "EnableSensitiveDataLogging": false
  },
  "Jwt": {
    "Issuer": "Noviq.Rtg.Development",
    "Audience": "Noviq.Rtg.Development.Client",
    "SigningKey": "development-only-signing-key-change-before-production-2026",
    "AccessTokenMinutes": 60,
    "ClockSkewSeconds": 30
  },
  "SecuritySeed": {
    "Enabled": false,
    "AdminUserName": "admin",
    "AdminDisplayName": "System Administrator",
    "AdminEmail": "admin@noviq.local",
    "AdminPassword": ""
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Information",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
'@

Write-Host ""
Write-Host "Authentication and authorization files created successfully."
Write-Host "Repository: $repoRoot"
