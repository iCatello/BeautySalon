namespace BeautySalon.Application.Common.Interfaces;

public record AvailableSlotResult(
    Guid OperatorId,
    string OperatorName,
    DateTime StartUtc,
    DateTime EndUtc,
    int TotalDurationMinutes,
    decimal TotalPrice);

public interface IAvailabilityService
{
    Task<IReadOnlyList<AvailableSlotResult>> GetAvailableSlotsAsync(
        Guid salonId,
        DateOnly date,
        IReadOnlyList<Guid> serviceIds,
        Guid? operatorId = null,
        CancellationToken ct = default);
}
