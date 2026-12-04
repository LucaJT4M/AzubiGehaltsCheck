using System.Security.Claims;
using System.Text;
using AzubiGehaltsCheck.Infrastructure;
using AzubiGehaltsCheck.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using System.Text.Json.Serialization;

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

// Configure the HTTP request pipeline.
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