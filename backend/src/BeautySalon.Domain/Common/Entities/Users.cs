namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;
using BeautySalon.Domain.Common.Enums;

public class User : BaseAuditableEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;


    // Se SalonAdmin o Operator, identifica la sede di competenza
    // Se Admin globale, resta null
    public Guid? SalonId { get; set; }
    public Salon? Salon { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}