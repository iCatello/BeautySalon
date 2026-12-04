namespace BeautySalon.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BeautySalon.Domain.Entities;

public class SalonClosureConfiguration : IEntityTypeConfiguration<SalonClosure>
{
    public void Configure(EntityTypeBuilder<SalonClosure> builder)
    {
        builder.ToTable("salon_closures");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Reason).HasMaxLength(300);

        builder.HasOne(x => x.Salon)
            .WithMany(s => s.Closures)
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
