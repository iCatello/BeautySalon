namespace BeautySalon.Domain.Entities;

using BeautySalon.Domain.Common;

public class Customer : BaseAuditableEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }

    // Collegamento opzionale all'account di sistema (Google OAuth / NextAuth)
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    // Collezione di affiliazioni ai saloni
    public ICollection<CustomerSalon> CustomerSalons { get; set; } = new List<CustomerSalon>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}