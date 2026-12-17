using HRManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRManagementSystem.Repository.Configurations;

public class TimecardConfiguration : IEntityTypeConfiguration<Timecard>
{
    public void Configure(EntityTypeBuilder<Timecard> builder)
    {
        builder.ToTable("Timecards");

        builder.Property(t => t.TotalActualHours)
            .HasPrecision(7, 2);

        builder.Property(t => t.ApprovedOvertimeHours)
            .HasPrecision(5, 2);

        builder.HasIndex(t => new { t.EmployeeId, t.Year, t.Month })
            .IsUnique();

        builder.HasOne(t => t.Employee)
            .WithMany(e => e.Timecards)
            .HasForeignKey(t => t.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
