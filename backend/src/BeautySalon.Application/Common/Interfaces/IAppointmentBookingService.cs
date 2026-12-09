namespace BeautySalon.Application.Common.Interfaces;

using BeautySalon.Domain.Common.Enums;

public record BookingItemInput(Guid ServiceId, Guid? OperatorId);

/// <param name="IsStaffBooking">
/// true = prenotazione inserita dal salone (telefono, walk-in): evita solo sovrapposizioni con altri
/// appuntamenti. false = cliente online: lo slot deve essere uno di quelli offerti dal motore di disponibilità.
/// </param>
public record BookingCommand(
    Guid SalonId,
    Guid CustomerId,
    DateTime StartUtc,
    IReadOnlyList<BookingItemInput> Items,
    decimal DepositAmount,
    bool IsStaffBooking,
    string? Notes = null);

public enum BookingFailure
{
    None = 0,
    /// <summary>Richiesta non valida (dati errati, servizio/operatore non coerenti).</summary>
    Invalid = 1,
    /// <summary>Slot non (più) disponibile.</summary>
    Conflict = 2
}

public record BookingResult(
    BookingFailure Failure,
    string? Message,
    Guid? AppointmentId = null,
    AppointmentStatus? Status = null,
    decimal TotalPrice = 0m)
{
    public bool Success => Failure == BookingFailure.None;
}

public interface IAppointmentBookingService
{
    Task<BookingResult> CreateAsync(BookingCommand command, CancellationToken ct = default);

    /// <summary>Sposta un appuntamento attivo mantenendo servizi, operatori e durate. Solo staff (nessun vincolo di griglia).</summary>
    Task<BookingResult> RescheduleAsync(Guid appointmentId, DateTime newStartUtc, CancellationToken ct = default);

    /// <summary>Riporta in stato attivo un appuntamento annullato/non presentato, solo se lo slot è ancora libero.</summary>
    Task<BookingResult> ReinstateAsync(Guid appointmentId, AppointmentStatus newStatus, CancellationToken ct = default);
}
