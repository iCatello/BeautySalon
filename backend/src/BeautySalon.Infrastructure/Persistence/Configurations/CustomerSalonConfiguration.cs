namespace BeautySalon.Infrastructure.Persistence.Configurations;

using BeautySalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class CustomerSalonConfiguration : IEntityTypeConfiguration<CustomerSalon>
{
    public void Configure(EntityTypeBuilder<CustomerSalon> builder)
    {
        builder.ToTable("customer_salons");

        // Chiave primaria composita
        builder.HasKey(cs => new { cs.CustomerId, cs.SalonId });

        // Relazione con Customer
        builder.HasOne(cs => cs.Customer)
            .WithMany(c => c.CustomerSalons)
            .HasForeignKey(cs => cs.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Relazione con Salon
        builder.HasOne(cs => cs.Salon)
            .WithMany(s => s.CustomerSalons)
            .HasForeignKey(cs => cs.SalonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(cs => cs.IsFavorite)
            .HasDefaultValue(false);

        builder.Property(cs => cs.Notes)
            .HasMaxLength(500);

        builder.HasIndex(cs => cs.SalonId);
    }
}