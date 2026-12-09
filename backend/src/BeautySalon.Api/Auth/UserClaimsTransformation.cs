namespace BeautySalon.Api.Auth;

using System.Globalization;
using System.Security.Claims;
using BeautySalon.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Dopo la validazione del JWT (che prova solo l'identità: email), carica dal database
/// ruoli, saloni di competenza, profilo cliente e operatori collegati all'utente
/// e li aggiunge come claim. I ruoli eventualmente scritti nel token vengono ignorati.
/// </summary>
public class UserClaimsTransformation : IClaimsTransformation
{
    // Identity aggiunta da questa trasformazione: ne prova l'avvenuta esecuzione (un token non può falsificarla).
    private const string DbIdentityType = "BeautySalon.DbClaims";

    // Claim che l'API genera da sola leggendo il database: se compaiono nel token vengono scartati.
    private static readonly string[] ReservedClaimTypes =
    {
        ClaimTypes.Role, "role", "roles",
        AuthClaims.UserId, AuthClaims.CustomerId, AuthClaims.SalonAdmin,
        AuthClaims.OperatorSalon, AuthClaims.OperatorId, AuthClaims.Resolved, AuthClaims.Inactive
    };

    private readonly ISalonDbContext _context;

    public UserClaimsTransformation(ISalonDbContext context)
    {
        _context = context;
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
            return principal;

        if (principal.Identities.Any(i => i.AuthenticationType == DbIdentityType))
            return principal;

        var email = (principal.FindFirst(AuthClaims.Email)?.Value
                     ?? principal.FindFirst(ClaimTypes.Email)?.Value)?.Trim().ToLowerInvariant();

        var identity = new ClaimsIdentity(DbIdentityType);

        if (!string.IsNullOrEmpty(email))
        {
            var user = await _context.Users
                .AsNoTracking()
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

            if (user is not null)
            {
                identity.AddClaim(new Claim(AuthClaims.UserId, user.Id.ToString()));

                if (!user.IsActive)
                {
                    identity.AddClaim(new Claim(AuthClaims.Inactive, "1"));
                }
                else
                {
                    foreach (var ur in user.UserRoles)
                    {
                        identity.AddClaim(new Claim(ClaimTypes.Role, ur.Role.Name));

                        if (ur.Role.Name == RoleNames.SalonAdmin && ur.SalonId.HasValue)
                            identity.AddClaim(new Claim(AuthClaims.SalonAdmin, ur.SalonId.Value.ToString()));

                        if (ur.Role.Name == RoleNames.Operator && ur.SalonId.HasValue)
                            identity.AddClaim(new Claim(AuthClaims.OperatorSalon, ur.SalonId.Value.ToString()));
                    }

                    var customerId = await _context.Customers
                        .AsNoTracking()
                        .Where(c => c.UserId == user.Id)
                        .Select(c => (Guid?)c.Id)
                        .FirstOrDefaultAsync();
                    if (customerId.HasValue)
                        identity.AddClaim(new Claim(AuthClaims.CustomerId, customerId.Value.ToString()));

                    var operatorIds = await _context.Operators
                        .AsNoTracking()
                        .Where(o => o.UserId == user.Id && o.IsActive)
                        .Select(o => o.Id)
                        .ToListAsync();
                    foreach (var operatorId in operatorIds)
                        identity.AddClaim(new Claim(AuthClaims.OperatorId, operatorId.ToString(), ClaimValueTypes.String));
                }
            }
        }

        var clone = principal.Clone();

        // Ruoli e claim interni scritti nel token non hanno alcun valore: restano solo quelli letti dal DB.
        foreach (var existing in clone.Identities)
        {
            foreach (var reserved in existing.Claims.Where(c => ReservedClaimTypes.Contains(c.Type)).ToList())
                existing.RemoveClaim(reserved);
        }

        clone.AddIdentity(identity);
        return clone;
    }

    internal static IReadOnlyCollection<Guid> ParseGuids(ClaimsPrincipal? principal, string claimType)
    {
        if (principal is null) return Array.Empty<Guid>();

        return principal.FindAll(claimType)
            .Select(c => Guid.TryParse(c.Value, CultureInfo.InvariantCulture, out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .Distinct()
            .ToList();
    }
}
