namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;
using BeautySalon.Domain.Common.Enums;
using BeautySalon.Domain.Enums;

public class Operator : BaseAuditableEntity
{
    public Guid SalonId { get; set; }
    public Salon Salon { get; set; } = null!;

    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public OperatorRole Role { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<OperatorService> OperatorServices { get; set; } = new List<OperatorService>();
    public ICollection<WorkingSchedule> WorkingSchedules { get; set; } = new List<WorkingSchedule>();
    public ICollection<OperatorAbsence> Absences { get; set; } = new List<OperatorAbsence>();
    public ICollection<AppointmentItem> AppointmentItems { get; set; } = new List<AppointmentItem>();
}