namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;
using BeautySalon.Domain.Enums;

public class OperatorAbsence : BaseAuditableEntity
{
    public Guid OperatorId { get; set; }
    public Operator Operator { get; set; } = null!;

    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public AbsenceReason Reason { get; set; }
    public string? Notes { get; set; }
}