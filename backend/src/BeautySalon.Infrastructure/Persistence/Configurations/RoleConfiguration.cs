namespace BeautySalon.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BeautySalon.Domain.Entities;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    // ID statici/fissi per permettere il seed certo e referenziabile
    public static readonly Guid AdminRoleId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid SalonAdminRoleId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid OperatorRoleId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    public static readonly Guid CustomerRoleId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(r => r.Name)
            .IsUnique();

        builder.Property(r => r.Description)
            .HasMaxLength(250);

        // Seed iniziale automatico via EF Core
        builder.HasData(
            new Role { Id = AdminRoleId, Name = "Admin", Description = "Amministratore globale di sistema" },
            new Role { Id = SalonAdminRoleId, Name = "SalonAdmin", Description = "Titolare / Amministratore di sede salone" },
            new Role { Id = OperatorRoleId, Name = "Operator", Description = "Staff / Operatore del salone" },
            new Role { Id = CustomerRoleId, Name = "Customer", Description = "Cliente finale del salone" }
        );
    }
}