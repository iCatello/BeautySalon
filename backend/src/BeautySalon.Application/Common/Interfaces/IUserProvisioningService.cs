namespace BeautySalon.Application.Common.Interfaces;

using BeautySalon.Domain.Entities;

public interface IUserProvisioningService
{
    /// <summary>
    /// Primo accesso (web o app): crea utente + profilo cliente + ruolo Customer se mancano (RF-AUTH-04),
    /// altrimenti restituisce l'utente esistente. Idempotente e sicuro con richieste simultanee.
    /// </summary>
    Task<User?> EnsureUserAsync(string normalizedEmail, string firstName, string lastName, CancellationToken ct = default);
}
