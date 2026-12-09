namespace BeautySalon.Api.Auth;

using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

public record TokenPair(string AccessToken, int AccessExpiresInSeconds, string RefreshToken, int RefreshExpiresInSeconds);

/// <summary>
/// Token dell'API per l'app mobile. L'access token ha lo stesso formato di quello del sito web (identità = email,
/// i permessi si leggono dal database). Il refresh token è un JWT con destinatario DIVERSO: non può essere usato
/// come access token e viceversa.
/// </summary>
public class MobileTokenService
{
    public const string RefreshUse = "refresh";

    private readonly SymmetricSecurityKey _key;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly string _refreshAudience;
    private readonly TimeSpan _accessLifetime;
    private readonly TimeSpan _refreshLifetime;

    public MobileTokenService(IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret mancante");
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        _issuer = configuration["Jwt:Issuer"] ?? "beauty-salon-frontend";
        _audience = configuration["Jwt:Audience"] ?? "beauty-salon-api";
        _refreshAudience = configuration["Jwt:RefreshAudience"] ?? "beauty-salon-api-refresh";
        _accessLifetime = TimeSpan.FromMinutes(configuration.GetValue("Jwt:AccessMinutes", 15));
        _refreshLifetime = TimeSpan.FromDays(configuration.GetValue("Jwt:RefreshDays", 30));
    }

    public TokenPair Issue(string email, string? displayName)
    {
        var now = DateTime.UtcNow;
        var handler = new JsonWebTokenHandler();
        var credentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256);

        string Create(string audience, TimeSpan lifetime, params Claim[] extra)
        {
            var claims = new List<Claim> { new("sub", email), new("email", email) };
            if (!string.IsNullOrWhiteSpace(displayName)) claims.Add(new Claim("name", displayName));
            claims.AddRange(extra);

            return handler.CreateToken(new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Issuer = _issuer,
                Audience = audience,
                IssuedAt = now,
                NotBefore = now,
                Expires = now.Add(lifetime),
                SigningCredentials = credentials
            });
        }

        return new TokenPair(
            Create(_audience, _accessLifetime),
            (int)_accessLifetime.TotalSeconds,
            Create(_refreshAudience, _refreshLifetime, new Claim("token_use", RefreshUse), new Claim("jti", Guid.NewGuid().ToString("N"))),
            (int)_refreshLifetime.TotalSeconds);
    }

    /// <summary>Email contenuta in un refresh token valido (firma, scadenza, destinatario e uso); altrimenti null.</summary>
    public async Task<string?> ValidateRefreshAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) || refreshToken.Length > 4096)
            return null;

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(refreshToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _issuer,
            ValidateAudience = true,
            ValidAudience = _refreshAudience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            IssuerSigningKey = _key,
            ClockSkew = TimeSpan.FromSeconds(30)
        });

        if (!result.IsValid)
            return null;

        var use = result.Claims.TryGetValue("token_use", out var u) ? u?.ToString() : null;
        if (use != RefreshUse)
            return null;

        return result.Claims.TryGetValue("email", out var e) ? e?.ToString()?.Trim().ToLowerInvariant() : null;
    }
}
