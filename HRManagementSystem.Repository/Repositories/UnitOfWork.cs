using HRManagementSystem.Repository.Data;

namespace HRManagementSystem.Repository.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(
        ApplicationDbContext context,
        IEmployeeRepository employees,
        IDepartmentRepository departments,
        IAttendanceRepository attendanceRecords,
        ITimecardRepository timecards,
        IPayrollRepository payrollRecords,
        ILeaveRequestRepository leaveRequests)
    {
        _context = context;
        Employees = employees;
        Departments = departments;
        AttendanceRecords = attendanceRecords;
        Timecards = timecards;
        PayrollRecords = payrollRecords;
        LeaveRequests = leaveRequests;
    }

    public IEmployeeRepository Employees { get; }
    public IDepartmentRepository Departments { get; }
    public IAttendanceRepository AttendanceRecords { get; }
    public ITimecardRepository Timecards { get; }
    public IPayrollRepository PayrollRecords { get; }
    public ILeaveRequestRepository LeaveRequests { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);

    public ValueTask DisposeAsync() => _context.DisposeAsync();
}
