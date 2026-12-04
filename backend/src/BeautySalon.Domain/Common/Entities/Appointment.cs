namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;
using BeautySalon.Domain.Common.Enums;
using BeautySalon.Domain.Enums;

public class Appointment : BaseAuditableEntity
{
    public Guid SalonId { get; set; }
    public Salon Salon { get; set; } = null!;

    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public AppointmentStatus Status { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal DepositAmount { get; set; } = 0m;
    public string? CancellationReason { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public Guid? CancelledByUserId { get; set; }
    public string? Notes { get; set; }
    public string Source { get; set; } = "Online";

    public ICollection<AppointmentItem> Items { get; set; } = new List<AppointmentItem>();
}