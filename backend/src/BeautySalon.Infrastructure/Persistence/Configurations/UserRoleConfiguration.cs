namespace BeautySalon.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BeautySalon.Domain.Entities;

public class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("user_roles");

        // PK dedicata su colonna Id singola
        builder.HasKey(ur => ur.Id);

        // Relazione con User
        builder.HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Relazione con Role
        builder.HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relazione opzionale con Salon
        builder.HasOne(ur => ur.Salon)
            .WithMany()
            .HasForeignKey(ur => ur.SalonId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);

        // Indice di ricerca rapida
        builder.HasIndex(ur => ur.SalonId);

        // Impedisce duplicati:
        // 1. Unicità per ruoli globali (quando SalonId è NULL)
        builder.HasIndex(ur => new { ur.UserId, ur.RoleId })
            .IsUnique()
            .HasFilter("\"salon_id\" IS NULL");

        // 2. Unicità per ruoli legati a un salone (quando SalonId è valorizzato)
        builder.HasIndex(ur => new { ur.UserId, ur.RoleId, ur.SalonId })
            .IsUnique()
            .HasFilter("\"salon_id\" IS NOT NULL");
    }
}