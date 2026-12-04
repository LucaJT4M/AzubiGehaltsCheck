using System.Security.Claims;
using System.Text;
using AzubiGehaltsCheck.Infrastructure;
using AzubiGehaltsCheck.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AzubiGehaltsCheck.Api.Middleware;

// config for the secret auth key stored in user secrets (when local dev)
var builder = WebApplication.CreateBuilder(args);
// Reads the same section the Infrastructure layer binds (JwtOptions.SectionName),
// so the key that signs and the key that validates are always the same one.
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT signing key is not configured.");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException("JWT signing key must be at least 32 bytes.");
}

builder.Services
    .AddAuthentication();

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.AddServiceDefaults();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Fehler im Produktivbetrieb als ProblemDetails (keine Stacktraces)
builder.Services.AddProblemDetails();

// CORS: ausschließlich die eigene Frontend-Adresse (Projektplan 5.3).
// Die Adresse wird je Umgebung konfiguriert (Cors:AllowedOrigins). Außerhalb der
// Entwicklung muss sie gesetzt sein und HTTPS verwenden, damit nicht versehentlich
// die lokale Entwicklungsadresse produktiv freigegeben wird.
var configuredOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

string[] allowedOrigins = configuredOrigins.Length > 0
    ? configuredOrigins
    : builder.Environment.IsDevelopment()
        ? ["http://localhost:5173"]
        : throw new InvalidOperationException(
            "Cors:AllowedOrigins is not configured. Set the frontend origin for this environment.");

if (allowedOrigins.Any(origin => !IsValidOrigin(origin)))
{
    throw new InvalidOperationException(
        "Cors:AllowedOrigins contains an invalid origin. Use absolute http(s) origins without a path.");
}

if (!builder.Environment.IsDevelopment() &&
    allowedOrigins.Any(origin => !origin.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
{
    throw new InvalidOperationException("Cors:AllowedOrigins must use HTTPS outside development.");
}

// HSTS: erzwingt HTTPS für ein Jahr, ausgeliefert über app.UseHsts() im Produktivbetrieb.
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = false;
    options.Preload = false;
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

// Rate Limiting für Login, Registrierung und Anspruchs-Check (Projektplan 5.3)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));

    options.AddPolicy("check", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));
});

// AutoMapper picks up every Profile-derived class (MappingProfile) in this assembly.
// Without a license key this only logs a warning; the key comes from
// configuration/env (AutoMapper:LicenseKey / AUTOMAPPER_LICENSE_KEY).
builder.Services.AddAutoMapper(cfg =>
{
    var licenseKey = builder.Configuration["AutoMapper:LicenseKey"];
    if (!string.IsNullOrWhiteSpace(licenseKey))
    {
        cfg.LicenseKey = licenseKey;
    }
}, typeof(Program).Assembly);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(static options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste only the JWT token"
    });

    options.AddSecurityRequirement(static document =>
    {
        var bearerReference = new OpenApiSecuritySchemeReference(
            referenceId: "Bearer",
            hostDocument: document,
            externalResource: null);

        return new OpenApiSecurityRequirement
        {
            { bearerReference, new List<string>() }
        };
    });
});

// Infrastructure (PostgreSQL + Identity)
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// this makes sure the db migrates automatically so you dont have to do it manual every time you update
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    await db.Database.MigrateAsync();

    // Startdaten (Leistungen + Regeln), nur wenn die Tabelle noch leer ist
    await DbSeeder.SeedAsync(db);
}

// Aspire health endpoints
app.MapDefaultEndpoints();
await EnsureRolesAsync(app.Services);

// Fehlerbehandlung: im Produktivbetrieb nur ProblemDetails, keine internen Details
if (!app.Environment.IsDevelopment())
{
    // Einheitliche ProblemDetails auch für Statuscodes ohne Body (404, 405, ...).
    app.UseStatusCodePages();
    app.UseExceptionHandler();
    app.UseHsts();
}

// Configure the HTTP request pipeline.
app.UseSecurityHeaders();
app.UseHttpsRedirection();
app.UseCors();
app.UseRateLimiter();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

// app.MapGroup("/auth")
// .MapIdentityApi<ApplicationUser>();

app.MapControllers();

app.Run();

static bool IsValidOrigin(string origin) =>
    Uri.TryCreate(origin, UriKind.Absolute, out var uri)
    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
    && !string.IsNullOrWhiteSpace(uri.Host)
    && uri.AbsolutePath == "/"
    && string.IsNullOrEmpty(uri.Query)
    && string.IsNullOrEmpty(uri.Fragment);

static async Task EnsureRolesAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    var roles = new[] { "User", "Admin" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create role '{role}': {string.Join(", ", result.Errors.Select(static e => e.Description))}");
            }
        }
    }
}