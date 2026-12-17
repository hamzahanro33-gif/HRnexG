namespace HRManagementSystem.Domain.Constants;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string HR = "HR";
    public const string Manager = "Manager";
    public const string Employee = "Employee";

    public static readonly IReadOnlyList<string> All =
    [
        Admin,
        HR,
        Manager,
        Employee
    ];
}
