namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;

public class WorkingSchedule : BaseAuditableEntity
{
    public Guid OperatorId { get; set; }
    public Operator Operator { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public TimeOnly? BreakStartTime { get; set; }
    public TimeOnly? BreakEndTime { get; set; }
}