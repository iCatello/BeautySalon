namespace BeautySalon.Api.Auth;

using BeautySalon.Domain.Entities;
using BeautySalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Primo accesso come amministratore (RF-AUTH-05).
/// Se è configurata l'email dell'amministratore iniziale (variabile d'ambiente ADMIN_EMAIL oppure
/// "Bootstrap:AdminEmail"), all'avvio l'utente viene creato (se manca) e gli viene assegnato il ruolo
/// Admin globale. L'operazione è idempotente e vale anche per utenti già registrati come clienti.
/// Dopo il primo accesso con quell'account Google l'app riconosce l'amministratore.
/// </summary>
public static class AdminBootstrapper
{
    public static async Task EnsureAdminAsync(
        SalonDbContext context,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken ct = default)
    {
        var email = (configuration["Bootstrap:AdminEmail"] ?? configuration["ADMIN_EMAIL"])
            ?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(email))
        {
            var anyAdmin = await context.UserRoles.AnyAsync(ur => ur.Role.Name == RoleNames.Admin, ct);
            if (!anyAdmin)
                logger.LogWarning(
                    "Nessun amministratore presente e ADMIN_EMAIL non configurata: impossibile accedere al pannello Admin. " +
                    "Imposta ADMIN_EMAIL (email dell'account Google) e riavvia, oppure usa lo script grant_admin.");
            return;
        }

        var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == RoleNames.Admin, ct);
        if (adminRole is null)
        {
            logger.LogError("Ruolo '{Role}' non trovato: le migrazioni sono state applicate?", RoleNames.Admin);
            return;
        }

        var user = await context.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email, ct);

        if (user is null)
        {
            user = new User { Email = email, FirstName = string.Empty, LastName = string.Empty, IsActive = true };
            context.Users.Add(user);
            logger.LogInformation("Creato utente amministratore iniziale: {Email}", email);
        }
        else if (!user.IsActive)
        {
            user.IsActive = true;
            logger.LogWarning("L'utente {Email} è l'amministratore configurato in ADMIN_EMAIL ed è stato riattivato.", email);
        }

        var hasAdminRole = user.UserRoles.Any(ur => ur.RoleId == adminRole.Id && ur.SalonId == null);
        if (!hasAdminRole)
        {
            // DbSet.Add (non la collezione dell'utente): per un utente già esistente EF tratterebbe la riga come già presente
            // (ha un Id) e genererebbe un UPDATE che non trova nulla.
            context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = adminRole.Id, SalonId = null });
            logger.LogInformation("Ruolo Admin assegnato a {Email}.", email);
        }

        await context.SaveChangesAsync(ct);
    }
}
