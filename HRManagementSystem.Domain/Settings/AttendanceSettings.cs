namespace HRManagementSystem.Domain.Settings;

public class AttendanceSettings
{
    public const string SectionName = "AttendanceSettings";

    public string CompanyTimeZoneId { get; set; } = "Arab Standard Time";
    public string WorkDayStartTime { get; set; } = "09:00";
    public string WorkDayEndTime { get; set; } = "17:00";
    public decimal StandardDailyHours { get; set; } = 8m;
    public int LateGracePeriodMinutes { get; set; } = 15;
}
