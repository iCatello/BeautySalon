using System.Text;
using BeautySalon.Api.Auth;
using BeautySalon.Application;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Infrastructure;
using BeautySalon.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Registrazione Layer
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();

// ---------------------------------------------------------------------------
// Autenticazione JWT Bearer
// Il token è firmato dal frontend (HS256) con un segreto condiviso e prova SOLO l'identità (email).
// Ruoli e permessi sono letti dal database (UserClaimsTransformation).
// Il segreto è OBBLIGATORIO: non esiste alcun valore di ripiego.
// ---------------------------------------------------------------------------
var jwtSecret = builder.Configuration["Jwt:Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret) || Encoding.UTF8.GetByteCount(jwtSecret) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Secret mancante o troppo corto (minimo 32 caratteri). " +
        "Impostalo con la variabile d'ambiente Jwt__Secret oppure con 'dotnet user-secrets set \"Jwt:Secret\" \"<valore>\"'. " +
        "Deve coincidere con BACKEND_JWT_SECRET del frontend.");
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "beauty-salon-frontend";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "beauty-salon-api";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Non rimappa i nomi dei claim: "email" resta "email" e un eventuale claim "role" nel token NON diventa un ruolo.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddScoped<IClaimsTransformation, UserClaimsTransformation>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// Accesso da app mobile: verifica ID token Google/Apple e rilascio token dell'API
builder.Services.AddSingleton<MobileTokenService>();
builder.Services.AddSingleton<IExternalIdentityValidator, ExternalIdentityValidator>();

// Limite di richieste per IP sugli endpoint di accesso (contro tentativi ripetuti)
var authPermitPerMinute = builder.Configuration.GetValue("RateLimit:AuthPerMinute", 20);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authPermitPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

// ---------------------------------------------------------------------------
// Autorizzazione
// Default e fallback: utente autenticato E attivo. Un endpoint è pubblico solo se ha [AllowAnonymous].
// ---------------------------------------------------------------------------
static bool IsActiveUser(AuthorizationHandlerContext ctx) => !ctx.User.HasClaim(c => c.Type == AuthClaims.Inactive);

var activeUserPolicy = new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .RequireAssertion(IsActiveUser)
    .Build();

builder.Services.AddAuthorization(options =>
{
    options.DefaultPolicy = activeUserPolicy;
    options.FallbackPolicy = activeUserPolicy;

    options.AddPolicy(AuthPolicies.Authenticated, policy => policy.RequireAuthenticatedUser());

    options.AddPolicy(AuthPolicies.AdminOnly, policy =>
        policy.RequireAuthenticatedUser().RequireAssertion(IsActiveUser).RequireRole(RoleNames.Admin));

    options.AddPolicy(AuthPolicies.SalonAdminOrAdmin, policy =>
        policy.RequireAuthenticatedUser().RequireAssertion(IsActiveUser)
              .RequireRole(RoleNames.Admin, RoleNames.SalonAdmin));

    options.AddPolicy(AuthPolicies.StaffOnly, policy =>
        policy.RequireAuthenticatedUser().RequireAssertion(IsActiveUser)
              .RequireRole(RoleNames.Admin, RoleNames.SalonAdmin, RoleNames.Operator));
});

// Swagger per .NET 8 con supporto Bearer
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Beauty Salon API",
        Version = "v1"
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header usando lo schema Bearer. Esempio: 'Bearer {token}'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// CORS limitato alle origini configurate (Cors:AllowedOrigins). Mai AllowAnyOrigin.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:3000" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Registra tutti gli handler presenti nel layer Application
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(BeautySalon.Application.Common.Interfaces.ISalonDbContext).Assembly));

var app = builder.Build();

app.UseCors("FrontendPolicy");

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
        logger.LogInformation("Verifica e applicazione migrazioni PostgreSQL in corso...");
        await context.Database.MigrateAsync();
        logger.LogInformation("Database PostgreSQL allineato con successo.");

        // Primo accesso amministratore (ADMIN_EMAIL)
        await AdminBootstrapper.EnsureAdminAsync(context, app.Configuration, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Errore durante l'avvio del database / bootstrap amministratore.");
        throw;
    }
}

// Swagger abilitato solo in sviluppo
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Beauty Salon API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
