namespace BeautySalon.Api.Controllers;

using BeautySalon.Api.Auth;
using BeautySalon.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Accesso dall'app mobile: l'app ottiene un ID token da Google o Apple, l'API lo verifica e rilascia i propri token.
/// Il segreto di firma non lascia mai il server.
/// </summary>
[ApiController]
[Route("api/auth/mobile")]
[AllowAnonymous]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase
{
    private readonly IExternalIdentityValidator _validator;
    private readonly MobileTokenService _tokens;
    private readonly IUserProvisioningService _provisioning;
    private readonly ISalonDbContext _context;

    public AuthController(IExternalIdentityValidator validator, MobileTokenService tokens, IUserProvisioningService provisioning, ISalonDbContext context)
    {
        _validator = validator;
        _tokens = tokens;
        _provisioning = provisioning;
        _context = context;
    }

    /// <param name="Provider">"google" o "apple"</param>
    /// <param name="IdToken">ID token ottenuto dall'SDK del provider sul telefono</param>
    /// <param name="FirstName">Apple fornisce il nome solo al primo accesso e fuori dal token: l'app lo inoltra</param>
    public record MobileLoginRequest(string Provider, string IdToken, string? FirstName, string? LastName);
    public record RefreshRequest(string RefreshToken);

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] MobileLoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Provider) || string.IsNullOrWhiteSpace(request.IdToken))
            return BadRequest("Provider e idToken sono obbligatori.");

        if (!_validator.IsConfigured(request.Provider))
            return BadRequest("Accesso con questo provider non disponibile.");

        var identity = await _validator.ValidateAsync(request.Provider, request.IdToken, ct);
        if (identity is null)
            return Unauthorized("Token non valido o email non verificata.");

        // Apple dà il nome solo al primo accesso e fuori dal token: se nel token manca (o è vuoto) vale quello inviato dall'app
        var firstName = !string.IsNullOrWhiteSpace(identity.FirstName) ? identity.FirstName : request.FirstName ?? string.Empty;
        var lastName = !string.IsNullOrWhiteSpace(identity.LastName) ? identity.LastName : request.LastName ?? string.Empty;

        var user = await _provisioning.EnsureUserAsync(identity.Email, firstName, lastName, ct);
        if (user is null)
            return StatusCode(StatusCodes.Status500InternalServerError);

        if (!user.IsActive)
            return StatusCode(StatusCodes.Status403Forbidden, "Account disattivato. Contatta il salone.");

        var pair = _tokens.Issue(user.Email, $"{user.FirstName} {user.LastName}".Trim());
        return Ok(ToResponse(pair, user));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var email = await _tokens.ValidateRefreshAsync(request.RefreshToken);
        if (email is null)
            return Unauthorized("Sessione scaduta: accedi di nuovo.");

        // L'utente può essere stato disattivato o eliminato dopo l'emissione del token
        var user = await _context.Users.AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email, ct);

        if (user is null || !user.IsActive)
            return Unauthorized("Sessione non più valida: accedi di nuovo.");

        var pair = _tokens.Issue(user.Email, $"{user.FirstName} {user.LastName}".Trim());
        return Ok(ToResponse(pair, user));
    }

    private static object ToResponse(TokenPair pair, BeautySalon.Domain.Entities.User user) => new
    {
        accessToken = pair.AccessToken,
        accessExpiresIn = pair.AccessExpiresInSeconds,
        refreshToken = pair.RefreshToken,
        refreshExpiresIn = pair.RefreshExpiresInSeconds,
        user = new
        {
            id = user.Id,
            email = user.Email,
            firstName = user.FirstName,
            lastName = user.LastName,
            isActive = user.IsActive,
            roles = user.UserRoles.Select(ur => new { roleName = ur.Role.Name, salonId = ur.SalonId })
        }
    };
}
