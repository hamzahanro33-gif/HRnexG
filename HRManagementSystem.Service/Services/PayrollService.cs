using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Enums;
using HRManagementSystem.Repository.Repositories;
using HRManagementSystem.Service.Interfaces;

namespace HRManagementSystem.Service.Services;

public class PayrollService : Interfaces.IPayrollService
{
    private readonly IUnitOfWork _unitOfWork;

    public PayrollService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task<PayrollRecord?> GetByEmployeeAndPeriodAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => _unitOfWork.PayrollRecords.GetByEmployeeAndPeriodAsync(employeeId, year, month, cancellationToken);

    public Task<PayrollRecord?> GetWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        => _unitOfWork.PayrollRecords.GetWithDetailsAsync(id, cancellationToken);

    public Task<IReadOnlyList<PayrollRecord>> GetPayslipsForEmployeeAsync(
        int employeeId,
        CancellationToken cancellationToken = default)
        => _unitOfWork.PayrollRecords.GetByEmployeeIdAsync(employeeId, cancellationToken);

    public async Task<HrPayrollPeriodOverview> GetHrPeriodOverviewAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var employees = (await _unitOfWork.Employees.GetAllWithDepartmentAsync(cancellationToken))
            .Where(e => e.IsActive)
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName)
            .ToList();

        var attendanceRecords = await _unitOfWork.AttendanceRecords.GetByMonthWithEmployeesAsync(year, month, cancellationToken);
        var attendanceByEmployee = attendanceRecords
            .Where(r => r.ClockOutAt.HasValue)
            .GroupBy(r => r.EmployeeId)
            .ToDictionary(g => g.Key, g => g.Count());
        var overtimeByEmployee = attendanceRecords
            .Where(r => r.ClockOutAt.HasValue)
            .GroupBy(r => r.EmployeeId)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.OvertimeHours));

        var timecards = await _unitOfWork.Timecards.GetByPeriodWithDetailsAsync(year, month, cancellationToken);
        var timecardByEmployee = timecards.ToDictionary(t => t.EmployeeId);

        var rows = new List<HrPayrollEmployeeRow>();
        foreach (var employee in employees)
        {
            attendanceByEmployee.TryGetValue(employee.Id, out var completedDays);
            overtimeByEmployee.TryGetValue(employee.Id, out var totalOvertime);
            timecardByEmployee.TryGetValue(employee.Id, out var timecard);

            rows.Add(new HrPayrollEmployeeRow
            {
                EmployeeId = employee.Id,
                EmployeeNumber = employee.EmployeeNumber,
                EmployeeName = employee.FullName,
                DepartmentName = employee.Department?.Name ?? "Unassigned",
                BaseSalary = employee.BaseSalary,
                CompletedAttendanceDays = completedDays,
                TimecardId = timecard?.Id,
                TimecardStatus = timecard?.Status.ToString() ?? "None",
                TotalActualHours = timecard?.TotalActualHours ?? 0,
                TotalOvertimeHours = totalOvertime,
                TotalLateMinutes = timecard?.TotalLateMinutes ?? 0,
                UnexcusedAbsences = timecard?.UnexcusedAbsences ?? 0,
                ApprovedOvertimeHours = timecard?.ApprovedOvertimeHours ?? 0,
                PayrollId = timecard?.PayrollRecord?.Id,
                PayrollStatus = timecard?.PayrollRecord?.Status.ToString() ?? "None",
                NetSalary = timecard?.PayrollRecord?.NetSalary
            });
        }

        return new HrPayrollPeriodOverview
        {
            Year = year,
            Month = month,
            Rows = rows,
            ActiveEmployees = employees.Count,
            EmployeesWithAttendance = attendanceByEmployee.Count,
            DraftTimecards = rows.Count(r => r.TimecardStatus == TimecardStatus.Draft.ToString()),
            FinalizedWithoutPayroll = rows.Count(r =>
                r.TimecardStatus == TimecardStatus.Finalized.ToString() && r.PayrollStatus == "None"),
            ProcessedPayrolls = rows.Count(r => r.PayrollStatus != "None"),
            TotalNetPayroll = rows.Where(r => r.NetSalary.HasValue).Sum(r => r.NetSalary!.Value)
        };
    }

    public async Task<PayrollRecord> ProcessPayrollFromTimecardAsync(
        int timecardId,
        CancellationToken cancellationToken = default)
    {
        var timecard = await _unitOfWork.Timecards.GetWithDetailsAsync(timecardId, cancellationToken)
            ?? throw new InvalidOperationException("Timecard not found.");

        if (timecard.Status != TimecardStatus.Finalized)
        {
            throw new InvalidOperationException("Payroll can only be generated from a finalized timecard.");
        }

        if (!timecard.Employee.IsActive)
        {
            throw new InvalidOperationException("Payroll cannot be processed for inactive employees.");
        }

        var existing = await _unitOfWork.PayrollRecords.GetByTimecardIdAsync(timecardId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var hourlyRate = timecard.Employee.BaseSalary / 160m;
        var lateDeduction = (timecard.TotalLateMinutes / 60m) * hourlyRate;
        var absenceDeduction = timecard.UnexcusedAbsences * (timecard.Employee.BaseSalary / 22m);
        var overtimePay = timecard.ApprovedOvertimeHours * hourlyRate * 1.5m;
        var grossSalary = timecard.Employee.BaseSalary;
        var otherDeductions = 0m;
        var otherAdditions = 0m;
        var netSalary = grossSalary - lateDeduction - absenceDeduction - otherDeductions + overtimePay + otherAdditions;

        if (netSalary < 0m)
        {
            throw new InvalidOperationException(
                "Calculated payroll is below zero. Review attendance and salary settings before processing this payroll.");
        }

        var payroll = new PayrollRecord
        {
            EmployeeId = timecard.EmployeeId,
            TimecardId = timecard.Id,
            Year = timecard.Year,
            Month = timecard.Month,
            BaseSalarySnapshot = timecard.Employee.BaseSalary,
            GrossSalary = grossSalary,
            LateDeduction = Math.Round(lateDeduction, 2),
            AbsenceDeduction = Math.Round(absenceDeduction, 2),
            OvertimePay = Math.Round(overtimePay, 2),
            OtherDeductions = otherDeductions,
            OtherAdditions = otherAdditions,
            NetSalary = Math.Round(netSalary, 2),
            Status = PayrollStatus.Processed,
            ProcessedAt = DateTime.UtcNow
        };

        await _unitOfWork.PayrollRecords.AddAsync(payroll, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return payroll;
    }

    public async Task<BulkPayrollResult> ProcessPayrollForPeriodAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var timecards = await _unitOfWork.Timecards.GetByPeriodWithDetailsAsync(year, month, cancellationToken);
        var candidates = timecards
            .Where(t => t.Status == TimecardStatus.Finalized && t.PayrollRecord is null && t.Employee.IsActive)
            .ToList();

        var processed = 0;
        var skipped = 0;

        foreach (var timecard in candidates)
        {
            await ProcessPayrollFromTimecardAsync(timecard.Id, cancellationToken);
            processed++;
        }

        skipped = timecards.Count(t => t.Status == TimecardStatus.Finalized && t.PayrollRecord is not null);

        return new BulkPayrollResult
        {
            ProcessedCount = processed,
            SkippedCount = skipped,
            Messages =
            [
                candidates.Count == 0
                    ? "No finalized timecards without payroll found for this period."
                    : $"Generated payroll for {processed} employee(s)."
            ]
        };
    }
}
