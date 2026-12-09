namespace BeautySalon.Application.Common.Interfaces;

/// <summary>
/// Utente autenticato della richiesta corrente. Ruoli, saloni di competenza e profilo cliente
/// sono letti dal DATABASE (mai dai ruoli scritti nel token), quindi un token non può
/// attribuirsi permessi che l'utente non ha.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Email normalizzata (minuscola) presa dal token firmato.</summary>
    string? Email { get; }

    Guid? UserId { get; }

    /// <summary>Id del profilo Customer collegato all'utente (se esiste).</summary>
    Guid? CustomerId { get; }

    /// <summary>Amministratore globale di sistema.</summary>
    bool IsAdmin { get; }

    IReadOnlyCollection<Guid> SalonAdminSalonIds { get; }
    IReadOnlyCollection<Guid> OperatorSalonIds { get; }
    IReadOnlyCollection<Guid> OperatorIds { get; }

    /// <summary>True se Admin globale oppure SalonAdmin di quel salone.</summary>
    bool IsSalonAdminOf(Guid salonId);

    /// <summary>True se Admin globale, SalonAdmin o Operator di quel salone.</summary>
    bool IsStaffOf(Guid salonId);
}
