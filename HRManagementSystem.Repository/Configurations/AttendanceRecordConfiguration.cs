using HRManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRManagementSystem.Repository.Configurations;

public class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords");

        builder.Property(a => a.ActualHoursWorked)
            .HasPrecision(5, 2);

        builder.Property(a => a.OvertimeHours)
            .HasPrecision(5, 2);

        builder.Property(a => a.Notes)
            .HasMaxLength(500);

        builder.HasIndex(a => new { a.EmployeeId, a.WorkDate })
            .IsUnique();

        builder.HasOne(a => a.Employee)
            .WithMany(e => e.AttendanceRecords)
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Timecard)
            .WithMany(t => t.AttendanceRecords)
            .HasForeignKey(a => a.TimecardId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
