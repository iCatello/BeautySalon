namespace BeautySalon.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BeautySalon.Domain.Entities;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointments");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(a => a.TotalPrice).HasPrecision(10, 2).IsRequired();
        builder.Property(a => a.DepositAmount).HasPrecision(10, 2).HasDefaultValue(0m);
        builder.Property(a => a.CancellationReason).HasMaxLength(500);
        builder.Property(a => a.CancelledAtUtc).HasColumnType("timestamp with time zone");

        builder.HasOne(a => a.Salon)
               .WithMany(s => s.Appointments)
               .HasForeignKey(a => a.SalonId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Customer)
               .WithMany(c => c.Appointments)
               .HasForeignKey(a => a.CustomerId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.SalonId, a.Status });
    }
}

public class AppointmentItemConfiguration : IEntityTypeConfiguration<AppointmentItem>
{
    public void Configure(EntityTypeBuilder<AppointmentItem> builder)
    {
        builder.ToTable("appointment_items");
        builder.HasKey(ai => ai.Id);

        builder.Property(ai => ai.StartUtc).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(ai => ai.EndUtc).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(ai => ai.AppliedPrice).HasPrecision(10, 2).IsRequired();

        builder.HasOne(ai => ai.Appointment)
               .WithMany(a => a.Items)
               .HasForeignKey(ai => ai.AppointmentId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ai => ai.Service)
               .WithMany()
               .HasForeignKey(ai => ai.ServiceId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ai => ai.Operator)
               .WithMany(o => o.AppointmentItems)
               .HasForeignKey(ai => ai.OperatorId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ai => new { ai.OperatorId, ai.StartUtc, ai.EndUtc });
    }
}