namespace BeautySalon.Api.Controllers;

using BeautySalon.Api.Auth;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly ISalonDbContext _context;
    private readonly ICurrentUser _currentUser;
    private readonly IUserProvisioningService _provisioning;

    public UsersController(ISalonDbContext context, ICurrentUser currentUser, IUserProvisioningService provisioning)
    {
        _context = context;
        _currentUser = currentUser;
        _provisioning = provisioning;
    }

    // L'email nel body (se presente) viene ignorata: l'identità arriva SEMPRE dal token firmato.
    public record SyncUserRequest(string? Email, string? FirstName, string? LastName);
    public record UpdateMeRequest(string FirstName, string LastName, string? PhoneNumber);
    public record AssignRoleRequest(string RoleName, Guid? SalonId);
    public record InviteUserRequest(string Email, string? FirstName, string? LastName, string RoleName, Guid? SalonId);

    private static readonly string[] SalonScopedRoles = { RoleNames.SalonAdmin, RoleNames.Operator };
    private static readonly string[] GlobalRoles = { RoleNames.Admin, RoleNames.Customer };

    /// <summary>
    /// Chiamato dal frontend (server-side) subito dopo il login Google: crea utente + profilo cliente
    /// al primo accesso (RF-AUTH-04) e restituisce profilo e ruoli. Richiede un token valido:
    /// l'email è quella del token, non quella del body. Accessibile anche agli utenti disattivati,
    /// così il frontend può mostrare il blocco.
    /// </summary>
    [HttpPost("sync")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    public async Task<IActionResult> SyncUser([FromBody] SyncUserRequest request, CancellationToken ct)
    {
        var normalizedEmail = _currentUser.Email;
        if (string.IsNullOrWhiteSpace(normalizedEmail))
            return Unauthorized();

        var user = await _provisioning.EnsureUserAsync(normalizedEmail, request.FirstName ?? string.Empty, request.LastName ?? string.Empty, ct);
        if (user is null)
            return StatusCode(StatusCodes.Status500InternalServerError);

        return Ok(ToProfile(user, phoneNumber: null));
    }

    [HttpGet("me")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        var email = _currentUser.Email;
        if (string.IsNullOrEmpty(email))
            return Unauthorized();

        var user = await LoadUserAsync(email, tracking: false, ct);
        if (user is null)
            return NotFound();

        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == user.Id, ct);

        return Ok(ToProfile(user, customer?.PhoneNumber));
    }

    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateMeRequest request, CancellationToken ct)
    {
        var email = _currentUser.Email;
        if (string.IsNullOrEmpty(email))
            return Unauthorized();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email, ct);
        if (user is null)
            return NotFound();

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;

        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.UserId == user.Id, ct);
        if (customer != null)
        {
            customer.FirstName = request.FirstName;
            customer.LastName = request.LastName;
            customer.PhoneNumber = request.PhoneNumber;
        }

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Eliminazione dell'account da parte del cliente (GDPR, obbligatoria per la pubblicazione su App Store).
    /// Annulla gli appuntamenti futuri, anonimizza i dati personali e disattiva l'accesso. Lo storico degli
    /// appuntamenti resta per il salone ma senza dati personali. L'account di uno staff si gestisce dall'amministratore.
    /// </summary>
    [HttpDelete("me")]
    [Authorize(Policy = AuthPolicies.Authenticated)]
    public async Task<IActionResult> DeleteMe(CancellationToken ct)
    {
        var email = _currentUser.Email;
        if (string.IsNullOrEmpty(email))
            return Unauthorized();

        var user = await _context.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email, ct);
        if (user is null)
            return NotFound();

        if (user.UserRoles.Any(ur => ur.Role.Name != RoleNames.Customer))
            return Conflict("Questo account ha un ruolo di gestione: per eliminarlo contatta l'amministratore.");

        var customers = await _context.Customers.Where(c => c.UserId == user.Id).ToListAsync(ct);
        var customerIds = customers.Select(c => c.Id).ToList();

        // Appuntamenti futuri ancora attivi: vengono annullati (lo slot torna libero per gli altri)
        var nowUtc = DateTime.UtcNow;
        var upcoming = await _context.Appointments
            .Where(a => customerIds.Contains(a.CustomerId)
                        && (a.Status == Domain.Common.Enums.AppointmentStatus.Confirmed || a.Status == Domain.Common.Enums.AppointmentStatus.Draft)
                        && a.Items.Any(i => i.EndUtc > nowUtc))
            .ToListAsync(ct);
        foreach (var a in upcoming)
        {
            a.Status = Domain.Common.Enums.AppointmentStatus.Cancelled;
            a.CancellationReason = "Account eliminato dal cliente";
            a.CancelledAtUtc = nowUtc;
        }

        // Anonimizzazione: l'anagrafica cliente resta (serve allo storico del salone) ma senza dati personali
        var links = await _context.CustomerSalons.Where(cs => customerIds.Contains(cs.CustomerId)).ToListAsync(ct);
        foreach (var l in links) l.Notes = null;
        foreach (var c in customers)
        {
            c.FirstName = "Cliente";
            c.LastName = "eliminato";
            c.Email = null;
            c.PhoneNumber = null;
            c.UserId = null;
        }

        // L'email viene liberata: la persona potrà registrarsi di nuovo come nuovo cliente
        user.Email = $"deleted-{user.Id:N}@deleted.invalid";
        user.FirstName = string.Empty;
        user.LastName = string.Empty;
        user.IsActive = false;
        _context.UserRoles.RemoveRange(user.UserRoles);

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetAllUsers(CancellationToken ct)
    {
        var users = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .OrderBy(u => u.Email)
            .Select(u => new
            {
                u.Id,
                u.Email,
                u.FirstName,
                u.LastName,
                u.IsActive,
                Roles = u.UserRoles.Select(ur => new { id = ur.Id, roleName = ur.Role.Name, salonId = ur.SalonId })
            })
            .ToListAsync(ct);

        return Ok(users);
    }

    public record SetUserActiveRequest(bool IsActive);

    /// <summary>True se, escludendo l'utente indicato, esiste almeno un altro amministratore attivo.</summary>
    private Task<bool> AnotherActiveAdminExistsAsync(Guid excludedUserId, CancellationToken ct) =>
        _context.UserRoles.AnyAsync(ur => ur.Role.Name == RoleNames.Admin && ur.UserId != excludedUserId && ur.User.IsActive, ct);

    /// <summary>Attiva o disattiva un utente. Un utente disattivato non può più usare né sito né app.</summary>
    [HttpPut("{id:guid}/active")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> SetUserActive(Guid id, [FromBody] SetUserActiveRequest request, CancellationToken ct)
    {
        var user = await _context.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return NotFound("Utente non trovato.");

        if (!request.IsActive)
        {
            if (id == _currentUser.UserId)
                return Conflict("Non puoi disattivare il tuo stesso account.");

            if (user.UserRoles.Any(ur => ur.Role.Name == RoleNames.Admin) && !await AnotherActiveAdminExistsAsync(id, ct))
                return Conflict("Non puoi disattivare l'ultimo amministratore attivo.");
        }

        user.IsActive = request.IsActive;
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Toglie un ruolo a un utente. Non si può togliere l'ultimo ruolo Admin attivo né il proprio.</summary>
    [HttpDelete("{id:guid}/roles/{userRoleId:guid}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> RemoveRole(Guid id, Guid userRoleId, CancellationToken ct)
    {
        var userRole = await _context.UserRoles.Include(ur => ur.Role)
            .FirstOrDefaultAsync(ur => ur.Id == userRoleId && ur.UserId == id, ct);
        if (userRole is null) return NotFound("Ruolo non trovato per questo utente.");

        if (userRole.Role.Name == RoleNames.Admin)
        {
            if (id == _currentUser.UserId)
                return Conflict("Non puoi toglierti il ruolo di amministratore.");
            if (!await AnotherActiveAdminExistsAsync(id, ct))
                return Conflict("Non puoi togliere il ruolo all'ultimo amministratore attivo.");
        }

        _context.UserRoles.Remove(userRole);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/roles")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> AssignRole(Guid id, [FromBody] AssignRoleRequest request, CancellationToken ct)
    {
        var user = await _context.Users.FindAsync(new object[] { id }, ct);
        if (user is null) return NotFound("Utente non trovato.");

        var validation = await ValidateRoleAsync(request.RoleName, request.SalonId, ct);
        if (validation.Error is not null) return BadRequest(validation.Error);

        var roleId = validation.RoleId!.Value;
        var exists = await _context.UserRoles.AnyAsync(
            ur => ur.UserId == id && ur.RoleId == roleId && ur.SalonId == request.SalonId, ct);
        if (exists) return Conflict("Ruolo già assegnato.");

        _context.UserRoles.Add(new UserRole { UserId = id, RoleId = roleId, SalonId = request.SalonId });
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// RF-AUTH-06: l'Admin pre-registra un SalonAdmin (o Operator) tramite email. La persona
    /// ottiene il ruolo al primo accesso con quell'account Google. (L'invio dell'email di invito
    /// sarà aggiunto con il modulo notifiche.)
    /// </summary>
    [HttpPost("invite")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> InviteUser([FromBody] InviteUserRequest request, CancellationToken ct)
    {
        var email = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            return BadRequest("Email non valida.");

        var validation = await ValidateRoleAsync(request.RoleName, request.SalonId, ct);
        if (validation.Error is not null) return BadRequest(validation.Error);

        var roleId = validation.RoleId!.Value;

        var user = await _context.Users.Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email, ct);

        if (user is null)
        {
            user = new User
            {
                Email = email,
                FirstName = request.FirstName?.Trim() ?? string.Empty,
                LastName = request.LastName?.Trim() ?? string.Empty,
                IsActive = true
            };
            _context.Users.Add(user);
        }

        if (user.UserRoles.Any(ur => ur.RoleId == roleId && ur.SalonId == request.SalonId))
            return Conflict("Ruolo già assegnato a questo utente.");

        // DbSet.Add: con un utente già esistente, aggiungere alla sua collezione genererebbe un UPDATE su una riga inesistente
        _context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId, SalonId = request.SalonId });
        await _context.SaveChangesAsync(ct);

        return Ok(new { userId = user.Id, email = user.Email, roleName = request.RoleName, salonId = request.SalonId });
    }

    private async Task<(Guid? RoleId, string? Error)> ValidateRoleAsync(string? roleName, Guid? salonId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(roleName))
            return (null, "Ruolo obbligatorio.");

        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == roleName, ct);
        if (role is null) return (null, "Ruolo non valido.");

        if (SalonScopedRoles.Contains(role.Name))
        {
            if (!salonId.HasValue) return (null, $"Il ruolo {role.Name} richiede un salone (salonId).");
            var salonExists = await _context.Salons.AnyAsync(s => s.Id == salonId.Value, ct);
            if (!salonExists) return (null, "Il salone specificato non esiste.");
        }
        else if (GlobalRoles.Contains(role.Name) && salonId.HasValue)
        {
            return (null, $"Il ruolo {role.Name} è globale: salonId non ammesso.");
        }

        return (role.Id, null);
    }

    private async Task<User?> LoadUserAsync(string normalizedEmail, bool tracking, CancellationToken ct)
    {
        IQueryable<User> query = _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role);

        if (!tracking) query = query.AsNoTracking();

        return await query.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, ct);
    }

    private static object ToProfile(User user, string? phoneNumber) => new
    {
        id = user.Id,
        email = user.Email,
        firstName = user.FirstName,
        lastName = user.LastName,
        phoneNumber,
        isActive = user.IsActive,
        roles = user.UserRoles.Select(ur => new
        {
            roleName = ur.Role.Name,
            salonId = ur.SalonId
        })
    };
}
