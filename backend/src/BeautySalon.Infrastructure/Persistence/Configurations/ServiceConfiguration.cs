namespace BeautySalon.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BeautySalon.Domain.Entities;

public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("services");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).HasMaxLength(150).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(500);
        builder.Property(s => s.DefaultPrice).HasPrecision(10, 2).IsRequired();
        builder.Property(s => s.DefaultDurationMinutes).IsRequired();
        builder.Property(s => s.ProcessingTimeMinutes).HasDefaultValue(0);
        builder.Property(s => s.BufferTimeMinutes).HasDefaultValue(0);

        builder.HasIndex(s => new { s.SalonId, s.Name });
    }
}

public class OperatorServiceConfiguration : IEntityTypeConfiguration<OperatorService>
{
    public void Configure(EntityTypeBuilder<OperatorService> builder)
    {
        builder.ToTable("operator_services");
        builder.HasKey(os => new { os.OperatorId, os.ServiceId });

        builder.Property(os => os.CustomPrice).HasPrecision(10, 2);

        builder.HasOne(os => os.Operator)
               .WithMany(o => o.OperatorServices)
               .HasForeignKey(os => os.OperatorId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(os => os.Service)
               .WithMany(s => s.OperatorServices)
               .HasForeignKey(os => os.ServiceId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}