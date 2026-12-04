namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;

public class SalonOpeningHour : BaseAuditableEntity
{
    public Guid SalonId { get; set; }
    public Salon Salon { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
    public TimeOnly? BreakStartTime { get; set; }
    public TimeOnly? BreakEndTime { get; set; }
}
