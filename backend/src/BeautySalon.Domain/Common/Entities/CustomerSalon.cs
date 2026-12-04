namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;

public class CustomerSalon : BaseAuditableEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public Guid SalonId { get; set; }
    public Salon Salon { get; set; } = null!;

    public bool IsFavorite { get; set; }
    public string? Notes { get; set; }
    public DateTime JoinedAtUtc { get; set; } = DateTime.UtcNow;
    public string Source { get; set; } = "Manual";
}