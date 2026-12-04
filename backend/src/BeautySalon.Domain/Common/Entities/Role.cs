namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;
using BeautySalon.Domain.Common.Enums;

public class Role : BaseAuditableEntity
{
    public string Name { get; set; } = string.Empty; // es. "Admin", "SalonAdmin", "Operator", "Customer"
    public string? Description { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}