namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;

public class SalonClosure : BaseAuditableEntity
{
    public Guid SalonId { get; set; }
    public Salon Salon { get; set; } = null!;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Reason { get; set; }
    public bool IsRecurringYearly { get; set; }
}
