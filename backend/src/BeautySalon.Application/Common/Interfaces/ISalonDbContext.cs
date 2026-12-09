namespace BeautySalon.Application.Common.Interfaces;

using BeautySalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

public interface ISalonDbContext
{
    DbSet<Salon> Salons { get; }
    DbSet<Operator> Operators { get; }
    DbSet<Service> Services { get; }
    DbSet<OperatorService> OperatorServices { get; }
    DbSet<WorkingSchedule> WorkingSchedules { get; }
    DbSet<OperatorAbsence> OperatorAbsences { get; }
    DbSet<Customer> Customers { get; }
    DbSet<CustomerSalon> CustomerSalons { get; } // <-- Aggiungi qui
    DbSet<Appointment> Appointments { get; }
    DbSet<AppointmentItem> AppointmentItems { get; }
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<SalonOpeningHour> SalonOpeningHours { get; }
    DbSet<SalonClosure> SalonClosures { get; }

    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}