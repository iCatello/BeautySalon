namespace BeautySalon.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BeautySalon.Domain.Entities;

public class OperatorConfiguration : IEntityTypeConfiguration<Operator>
{
    public void Configure(EntityTypeBuilder<Operator> builder)
    {
        builder.ToTable("operators");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(o => o.LastName).HasMaxLength(100).IsRequired();
        builder.Property(o => o.Email).HasMaxLength(150).IsRequired();
        builder.Property(o => o.PhoneNumber).HasMaxLength(30);
        builder.Property(o => o.Role).HasConversion<string>().HasMaxLength(30).IsRequired();

        builder.HasIndex(o => new { o.SalonId, o.Email }).IsUnique();

        builder.HasMany(o => o.WorkingSchedules)
               .WithOne(ws => ws.Operator)
               .HasForeignKey(ws => ws.OperatorId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(o => o.Absences)
               .WithOne(a => a.Operator)
               .HasForeignKey(a => a.OperatorId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

public class WorkingScheduleConfiguration : IEntityTypeConfiguration<WorkingSchedule>
{
    public void Configure(EntityTypeBuilder<WorkingSchedule> builder)
    {
        builder.ToTable("working_schedules");
        builder.HasKey(ws => ws.Id);

        builder.Property(ws => ws.DayOfWeek).HasConversion<int>().IsRequired();
        builder.Property(ws => ws.StartTime).HasColumnType("time").IsRequired();
        builder.Property(ws => ws.EndTime).HasColumnType("time").IsRequired();
        builder.Property(ws => ws.BreakStartTime).HasColumnType("time");
        builder.Property(ws => ws.BreakEndTime).HasColumnType("time");

        builder.HasIndex(ws => new { ws.OperatorId, ws.DayOfWeek });
    }
}

public class OperatorAbsenceConfiguration : IEntityTypeConfiguration<OperatorAbsence>
{
    public void Configure(EntityTypeBuilder<OperatorAbsence> builder)
    {
        builder.ToTable("operator_absences");
        builder.HasKey(oa => oa.Id);

        builder.Property(oa => oa.StartUtc).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(oa => oa.EndUtc).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(oa => oa.Reason).HasConversion<string>().HasMaxLength(50).IsRequired();
        builder.Property(oa => oa.Notes).HasMaxLength(300);

        builder.HasIndex(oa => new { oa.OperatorId, oa.StartUtc, oa.EndUtc });
    }
}