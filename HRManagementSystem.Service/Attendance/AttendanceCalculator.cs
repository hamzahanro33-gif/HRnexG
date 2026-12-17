using HRManagementSystem.Domain.Settings;

namespace HRManagementSystem.Service.Attendance;

public static class AttendanceCalculator
{
    public static DateOnly GetWorkDate(DateTimeOffset timestamp, AttendanceSettings settings)
    {
        var local = ToCompanyLocal(timestamp, settings);
        return DateOnly.FromDateTime(local.DateTime);
    }

    public static DateTimeOffset ToCompanyLocal(DateTimeOffset timestamp, AttendanceSettings settings)
    {
        var timeZone = ResolveTimeZone(settings);
        return TimeZoneInfo.ConvertTime(timestamp, timeZone);
    }

    public static int CalculateLateMinutes(
        DateTimeOffset clockInAt,
        DateOnly workDate,
        AttendanceSettings settings)
    {
        var timeZone = ResolveTimeZone(settings);
        var scheduledStart = GetScheduledStart(workDate, settings, timeZone);
        var graceEnd = scheduledStart.AddMinutes(settings.LateGracePeriodMinutes);

        if (clockInAt <= graceEnd)
        {
            return 0;
        }

        var rawLateMinutes = (int)Math.Ceiling((clockInAt - scheduledStart).TotalMinutes);
        return Math.Max(0, rawLateMinutes - settings.LateGracePeriodMinutes);
    }

    public static decimal CalculateActualHoursWorked(DateTimeOffset clockInAt, DateTimeOffset clockOutAt)
    {
        if (clockOutAt <= clockInAt)
        {
            return 0m;
        }

        return Math.Round((decimal)(clockOutAt - clockInAt).TotalHours, 2);
    }

    public static decimal CalculateOvertimeHours(decimal actualHoursWorked, AttendanceSettings settings)
    {
        return Math.Max(0m, Math.Round(actualHoursWorked - settings.StandardDailyHours, 2));
    }

    private static DateTimeOffset GetScheduledStart(
        DateOnly workDate,
        AttendanceSettings settings,
        TimeZoneInfo timeZone)
    {
        if (!TimeOnly.TryParse(settings.WorkDayStartTime, out var startTime))
        {
            startTime = new TimeOnly(9, 0);
        }

        var localDateTime = workDate.ToDateTime(startTime);
        var offset = timeZone.GetUtcOffset(localDateTime);
        return new DateTimeOffset(localDateTime, offset);
    }

    private static TimeZoneInfo ResolveTimeZone(AttendanceSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.CompanyTimeZoneId))
        {
            throw new InvalidOperationException("Attendance:CompanyTimeZoneId must be configured with a valid time zone.");
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(settings.CompanyTimeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new InvalidOperationException(
                $"Configured attendance time zone '{settings.CompanyTimeZoneId}' is not available. Configure a valid IANA or Windows time zone ID.", ex);
        }
    }
}
