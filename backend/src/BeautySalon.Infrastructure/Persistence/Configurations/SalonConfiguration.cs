namespace BeautySalon.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BeautySalon.Domain.Entities;

public class SalonConfiguration : IEntityTypeConfiguration<Salon>
{
    public void Configure(EntityTypeBuilder<Salon> builder)
    {
        builder.ToTable("salons");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).HasMaxLength(150).IsRequired();
        builder.Property(s => s.Address).HasMaxLength(250).IsRequired();
        builder.Property(s => s.City).HasMaxLength(100).IsRequired();
        builder.Property(s => s.TimeZoneId).HasMaxLength(50).HasDefaultValue("Europe/Rome");
        builder.Property(s => s.PhoneNumber).HasMaxLength(30);

        builder.HasMany(s => s.Operators)
               .WithOne(o => o.Salon)
               .HasForeignKey(o => o.SalonId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Services)
               .WithOne(srv => srv.Salon)
               .HasForeignKey(srv => srv.SalonId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}