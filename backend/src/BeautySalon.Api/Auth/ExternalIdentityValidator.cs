namespace BeautySalon.Api.Auth;

using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

public record ExternalIdentity(string Provider, string Subject, string Email, string? FirstName, string? LastName);

public interface IExternalIdentityValidator
{
    /// <summary>True se il provider è configurato (ha almeno un client id ammesso).</summary>
    bool IsConfigured(string provider);

    /// <summary>
    /// Verifica un ID token di Google/Apple: firma (chiavi pubbliche del provider), emittente, destinatario
    /// (i nostri client id), scadenza ed email verificata. Null se il token non è valido.
    /// </summary>
    Task<ExternalIdentity?> ValidateAsync(string provider, string idToken, CancellationToken ct = default);
}

/// <summary>
/// Validazione degli ID token OpenID Connect di Google e Apple. Le chiavi pubbliche si scaricano dal documento
/// di discovery del provider e restano in cache; se la firma non torna si rilegge una volta (rotazione chiavi).
/// </summary>
public class ExternalIdentityValidator : IExternalIdentityValidator
{
    private sealed record ProviderSettings(string Authority, string[] Issuers, string[] ClientIds);

    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<ExternalIdentityValidator> _logger;
    private sealed class KeyCache
    {
        public IList<SecurityKey> Keys { get; set; } = new List<SecurityKey>();
        public DateTimeOffset FetchedAt { get; set; } = DateTimeOffset.MinValue;
        public SemaphoreSlim Gate { get; } = new(1, 1);
    }

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly TimeSpan KeyLifetime = TimeSpan.FromHours(6);
    // Rilettura forzata (chiave non trovata) al massimo ogni 5 minuti: un token con "kid" inventato non può martellare il provider
    private static readonly TimeSpan MinForcedRefresh = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<string, KeyCache> _caches = new();

    public ExternalIdentityValidator(IConfiguration configuration, IHostEnvironment environment, ILogger<ExternalIdentityValidator> logger)
    {
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    private ProviderSettings? Settings(string provider)
    {
        switch (provider.Trim().ToLowerInvariant())
        {
            case "google":
            {
                var authority = _configuration["Auth:Google:Authority"] ?? "https://accounts.google.com";
                var issuers = _configuration.GetSection("Auth:Google:Issuers").Get<string[]>()
                              ?? new[] { "https://accounts.google.com", "accounts.google.com" };
                return Build(authority, issuers, "Auth:Google:ClientIds");
            }
            case "apple":
            {
                var authority = _configuration["Auth:Apple:Authority"] ?? "https://appleid.apple.com";
                return Build(authority, new[] { authority }, "Auth:Apple:ClientIds");
            }
            default:
                return null;
        }
    }

    private ProviderSettings? Build(string authority, string[] issuers, string clientIdsKey)
    {
        var ids = (_configuration.GetSection(clientIdsKey).Get<string[]>() ?? Array.Empty<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()).ToArray();
        return ids.Length == 0 ? null : new ProviderSettings(authority.TrimEnd('/'), issuers, ids);
    }

    public bool IsConfigured(string provider) => Settings(provider) is not null;

    public async Task<ExternalIdentity?> ValidateAsync(string provider, string idToken, CancellationToken ct = default)
    {
        var settings = Settings(provider);
        if (settings is null || string.IsNullOrWhiteSpace(idToken) || idToken.Length > 8192)
            return null;

        for (var attempt = 0; attempt < 2; attempt++)
        {
            IList<SecurityKey> keys;
            try
            {
                keys = await GetKeysAsync(settings.Authority, forceRefresh: attempt == 1, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Impossibile leggere le chiavi pubbliche di {Provider}", provider);
                return null;
            }

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(idToken, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuers = settings.Issuers,
                ValidateAudience = true,
                ValidAudiences = settings.ClientIds,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = keys,
                ClockSkew = TimeSpan.FromMinutes(2)
            });

            if (result.IsValid)
                return ToIdentity(provider, result.Claims);

            // Chiave non trovata: il provider può aver ruotato le chiavi, si rilegge una volta
            if (attempt == 0 && result.Exception is SecurityTokenSignatureKeyNotFoundException)
                continue;

            _logger.LogWarning("ID token {Provider} rifiutato: {Reason}", provider, result.Exception?.GetType().Name);
            return null;
        }

        return null;
    }

    /// <summary>Chiavi pubbliche del provider: documento di discovery -> jwks_uri -> chiavi, in cache per 6 ore.</summary>
    private async Task<IList<SecurityKey>> GetKeysAsync(string authority, bool forceRefresh, CancellationToken ct)
    {
        var cache = _caches.GetOrAdd(authority, _ => new KeyCache());
        await cache.Gate.WaitAsync(ct);
        try
        {
            var age = DateTimeOffset.UtcNow - cache.FetchedAt;
            var hasKeys = cache.Keys.Count > 0;
            if (hasKeys && age < KeyLifetime && !(forceRefresh && age > MinForcedRefresh))
                return cache.Keys;

            EnsureAllowedScheme(authority);
            var discovery = await Http.GetStringAsync(authority + "/.well-known/openid-configuration", ct);
            using var doc = JsonDocument.Parse(discovery);
            var jwksUri = doc.RootElement.GetProperty("jwks_uri").GetString()
                          ?? throw new InvalidOperationException("jwks_uri mancante nel documento di discovery");

            EnsureAllowedScheme(jwksUri);
            var jwks = await Http.GetStringAsync(jwksUri, ct);

            cache.Keys = new JsonWebKeySet(jwks).GetSigningKeys().ToList();
            cache.FetchedAt = DateTimeOffset.UtcNow;
            return cache.Keys;
        }
        finally
        {
            cache.Gate.Release();
        }
    }

    // HTTPS obbligatorio; HTTP solo in sviluppo (provider simulato nei test)
    private void EnsureAllowedScheme(string url)
    {
        var uri = new Uri(url);
        var ok = uri.Scheme == Uri.UriSchemeHttps || (_environment.IsDevelopment() && uri.Scheme == Uri.UriSchemeHttp);
        if (!ok) throw new InvalidOperationException($"Indirizzo non consentito: {uri.Scheme}");
    }

    private static ExternalIdentity? ToIdentity(string provider, IDictionary<string, object> claims)
    {
        string? Str(string key) => claims.TryGetValue(key, out var v) ? v?.ToString() : null;

        var subject = Str("sub");
        var email = Str("email")?.Trim().ToLowerInvariant();
        var verified = string.Equals(Str("email_verified"), "true", StringComparison.OrdinalIgnoreCase);

        // Senza email verificata non ci si può fidare dell'identità
        if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(email) || !email.Contains('@') || !verified)
            return null;

        var first = Str("given_name");
        var last = Str("family_name");
        if (string.IsNullOrWhiteSpace(first) && string.IsNullOrWhiteSpace(last) && !string.IsNullOrWhiteSpace(Str("name")))
        {
            var parts = Str("name")!.Trim().Split(' ', 2);
            first = parts[0];
            last = parts.Length > 1 ? parts[1] : null;
        }

        return new ExternalIdentity(provider.Trim().ToLowerInvariant(), subject, email, first, last);
    }
}
