namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;

public class AppointmentItem : BaseAuditableEntity
{
    public Guid AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    public Guid OperatorId { get; set; }
    public Operator Operator { get; set; } = null!;

    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public decimal AppliedPrice { get; set; }
}