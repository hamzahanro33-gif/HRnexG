namespace HRManagementSystem.Repository.Repositories;

public interface IUnitOfWork : IAsyncDisposable
{
    IEmployeeRepository Employees { get; }
    IDepartmentRepository Departments { get; }
    IAttendanceRepository AttendanceRecords { get; }
    ITimecardRepository Timecards { get; }
    IPayrollRepository PayrollRecords { get; }
    ILeaveRequestRepository LeaveRequests { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
