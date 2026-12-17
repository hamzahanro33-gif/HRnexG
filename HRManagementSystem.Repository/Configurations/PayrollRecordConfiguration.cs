using HRManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRManagementSystem.Repository.Configurations;

public class PayrollRecordConfiguration : IEntityTypeConfiguration<PayrollRecord>
{
    public void Configure(EntityTypeBuilder<PayrollRecord> builder)
    {
        builder.ToTable("PayrollRecords");

        builder.Property(p => p.BaseSalarySnapshot).HasPrecision(18, 2);
        builder.Property(p => p.GrossSalary).HasPrecision(18, 2);
        builder.Property(p => p.LateDeduction).HasPrecision(18, 2);
        builder.Property(p => p.AbsenceDeduction).HasPrecision(18, 2);
        builder.Property(p => p.OvertimePay).HasPrecision(18, 2);
        builder.Property(p => p.OtherDeductions).HasPrecision(18, 2);
        builder.Property(p => p.OtherAdditions).HasPrecision(18, 2);
        builder.Property(p => p.NetSalary).HasPrecision(18, 2);

        builder.Property(p => p.Notes)
            .HasMaxLength(1000);

        builder.HasIndex(p => new { p.EmployeeId, p.Year, p.Month })
            .IsUnique();

        builder.HasOne(p => p.Employee)
            .WithMany(e => e.PayrollRecords)
            .HasForeignKey(p => p.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Timecard)
            .WithOne(t => t.PayrollRecord)
            .HasForeignKey<PayrollRecord>(p => p.TimecardId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
