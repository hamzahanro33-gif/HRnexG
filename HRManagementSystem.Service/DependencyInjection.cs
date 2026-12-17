using HRManagementSystem.Service.Interfaces;
using HRManagementSystem.Service.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HRManagementSystem.Service;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceLayer(this IServiceCollection services)
    {
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<ITimecardService, TimecardService>();
        services.AddScoped<IPayrollService, PayrollService>();
        services.AddScoped<ILeaveRequestService, LeaveRequestService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IDepartmentReportService, DepartmentReportService>();

        return services;
    }
}
