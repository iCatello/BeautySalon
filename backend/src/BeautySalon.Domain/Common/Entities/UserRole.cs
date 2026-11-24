namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;
using BeautySalon.Domain.Common.Enums;

public class UserRole : BaseAuditableEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;

    // NULL per ruoli globali (es. Admin di sistema)
    // VALORIZZATO per ruoli specifici di sede (SalonAdmin, Operator)
    public Guid? SalonId { get; set; }
    public Salon? Salon { get; set; }
}