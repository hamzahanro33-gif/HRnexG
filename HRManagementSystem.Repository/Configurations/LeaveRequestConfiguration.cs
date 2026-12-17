using HRManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRManagementSystem.Repository.Configurations;

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable("LeaveRequests");

        builder.Property(l => l.TotalDays)
            .HasPrecision(5, 1);

        builder.Property(l => l.Reason)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(l => l.ManagerComments)
            .HasMaxLength(1000);

        builder.Property(l => l.HRComments)
            .HasMaxLength(1000);

        builder.HasOne(l => l.Employee)
            .WithMany(e => e.LeaveRequests)
            .HasForeignKey(l => l.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(l => l.ManagerReviewedBy)
            .WithMany()
            .HasForeignKey(l => l.ManagerReviewedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.HRReviewedBy)
            .WithMany()
            .HasForeignKey(l => l.HRReviewedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => new { l.EmployeeId, l.StartDate, l.EndDate });
    }
}
