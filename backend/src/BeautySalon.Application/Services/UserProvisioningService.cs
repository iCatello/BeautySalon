namespace BeautySalon.Application.Services;

using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public class UserProvisioningService : IUserProvisioningService
{
    private const string CustomerRoleName = "Customer";

    private readonly ISalonDbContext _context;

    public UserProvisioningService(ISalonDbContext context)
    {
        _context = context;
    }

    public async Task<User?> EnsureUserAsync(string normalizedEmail, string firstName, string lastName, CancellationToken ct = default)
    {
        firstName = (firstName ?? string.Empty).Trim();
        lastName = (lastName ?? string.Empty).Trim();

        var user = await LoadAsync(normalizedEmail, tracking: true, ct);

        if (user is null)
        {
            user = new User { Email = normalizedEmail, FirstName = firstName, LastName = lastName, IsActive = true };
            _context.Users.Add(user);

            // Crea (o collega) il record Customer
            var existingCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Email != null && c.Email.ToLower() == normalizedEmail, ct);

            if (existingCustomer is null)
            {
                _context.Customers.Add(new Customer { Email = normalizedEmail, FirstName = firstName, LastName = lastName, UserId = user.Id });
            }
            else if (existingCustomer.UserId is null)
            {
                existingCustomer.UserId = user.Id;
            }

            var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == CustomerRoleName, ct);
            if (customerRole != null)
                _context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = customerRole.Id, SalonId = null });

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Due richieste simultanee al primo accesso: l'altra ha già creato l'utente.
                // Si rilegge senza tracking (nessun altro SaveChanges in questa richiesta).
                return await LoadAsync(normalizedEmail, tracking: false, ct);
            }
        }
        else if (user.IsActive && string.IsNullOrEmpty(user.FirstName) && string.IsNullOrEmpty(user.LastName)
                 && (firstName.Length > 0 || lastName.Length > 0))
        {
            // Utenti pre-registrati dall'amministratore (invito / ADMIN_EMAIL): completa il nome al primo login.
            user.FirstName = firstName;
            user.LastName = lastName;
            await _context.SaveChangesAsync(ct);
        }

        return await LoadAsync(normalizedEmail, tracking: false, ct);
    }

    private async Task<User?> LoadAsync(string normalizedEmail, bool tracking, CancellationToken ct)
    {
        IQueryable<User> query = _context.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role);
        if (!tracking) query = query.AsNoTracking();
        return await query.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, ct);
    }
}
