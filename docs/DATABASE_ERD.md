# HR Management System — Database Schema & ERD

This document describes the SQL Server database design for the graduation HRMS project. The schema supports ASP.NET Core Identity with four roles, daily attendance tracking, monthly timecard aggregation, payroll generation, and multi-stage leave approval.

## Entity Relationship Diagram

```mermaid
erDiagram
    AspNetUsers ||--o| Employees : "has profile"
    AspNetRoles ||--o{ AspNetUserRoles : assigns
    AspNetUsers ||--o{ AspNetUserRoles : belongs

    Departments ||--o{ Employees : contains
    Employees ||--o| Departments : manages

    Employees ||--o{ AttendanceRecords : logs
    Employees ||--o{ Timecards : owns
    Employees ||--o{ PayrollRecords : receives
    Employees ||--o{ LeaveRequests : submits

    Timecards ||--o{ AttendanceRecords : aggregates
    Timecards ||--o| PayrollRecords : drives

    LeaveRequests }o--o| Employees : "manager review"
    LeaveRequests }o--o| Employees : "HR review"

    AspNetUsers {
        string Id PK
        string UserName
        string Email
        bool IsActive
    }

    Departments {
        int Id PK
        string Name
        string Code UK
        int ManagerId FK
        bool IsActive
    }

    Employees {
        int Id PK
        string UserId FK UK
        string EmployeeNumber UK
        string FirstName
        string LastName
        decimal BaseSalary
        decimal AnnualLeaveBalance
        decimal SickLeaveBalance
        int DepartmentId FK
        bool IsActive
    }

    AttendanceRecords {
        int Id PK
        int EmployeeId FK
        date WorkDate
        datetimeoffset ClockInAt
        datetimeoffset ClockOutAt
        decimal ActualHoursWorked
        int LateMinutes
        int Status
        int TimecardId FK
    }

    Timecards {
        int Id PK
        int EmployeeId FK
        int Year
        int Month
        decimal TotalActualHours
        int TotalLateMinutes
        int UnexcusedAbsences
        decimal ApprovedOvertimeHours
        int Status
    }

    PayrollRecords {
        int Id PK
        int EmployeeId FK
        int TimecardId FK UK
        int Year
        int Month
        decimal BaseSalarySnapshot
        decimal NetSalary
        int Status
    }

    LeaveRequests {
        int Id PK
        int EmployeeId FK
        int LeaveType
        date StartDate
        date EndDate
        decimal TotalDays
        int Status
        int ManagerReviewedById FK
        int HRReviewedById FK
    }
```

## Attendance → Timecard → Payroll Pipeline

The three modules are linked programmatically so payroll always derives from verified attendance data:

```mermaid
flowchart LR
    A[Daily AttendanceRecords] -->|rolled up monthly| B[Timecard]
    B -->|finalized| C[PayrollRecord]
    B -.->|FK TimecardId on each row| A
    C -.->|required FK TimecardId| B
```

1. **AttendanceRecords** — one row per employee per work day (unique index on `EmployeeId + WorkDate`). Stores clock-in/out timestamps as `DateTimeOffset` for timezone accuracy.
2. **Timecards** — monthly summary per employee (unique index on `EmployeeId + Year + Month`). When generated, unassigned attendance rows for that period receive `TimecardId`.
3. **PayrollRecords** — one payroll slip per employee per month, with a **required** FK to the finalized timecard. Deductions and overtime are calculated from timecard totals.

## Identity & Role Model

| Role | Constant | Typical Capabilities |
|------|----------|----------------------|
| Admin | `RoleNames.Admin` | Full system override |
| HR | `RoleNames.HR` | Employee CRUD, salary, manager assignment, final leave approval, payroll |
| Manager | `RoleNames.Manager` | Department leave/departure approval |
| Employee | `RoleNames.Employee` | Clock in/out, view payslips, submit requests |

- `ApplicationUser` extends `IdentityUser` with `IsActive` for account lifecycle control.
- Each `Employee` links 1:1 to an `ApplicationUser` via `Employees.UserId`.
- Roles are stored in standard ASP.NET Identity tables (`AspNetRoles`, `AspNetUserRoles`).

## Core Tables

### Departments
Organizational units. `ManagerId` references the employee who manages the department (optional until assigned by HR).

### Employees
Workforce profiles including base salary and leave balances. `IsActive = false` blocks attendance, payroll, and login (enforced by middleware + service rules).

### AttendanceRecords
| Column | Purpose |
|--------|---------|
| `WorkDate` | Calendar day being tracked |
| `ClockInAt` / `ClockOutAt` | Timezone-aware timestamps |
| `ActualHoursWorked` | Computed on clock-out |
| `LateMinutes` | Used for payroll deductions |
| `Status` | Present, Absent, Partial, OnLeave |
| `TimecardId` | Set when included in a monthly timecard |

### Timecards
| Column | Purpose |
|--------|---------|
| `TotalActualHours` | Sum of daily hours |
| `TotalLateMinutes` | Sum of late minutes |
| `UnexcusedAbsences` | Count of absent days |
| `ApprovedOvertimeHours` | HR-approved overtime |
| `Status` | Draft → Finalized |

### PayrollRecords
| Column | Purpose |
|--------|---------|
| `TimecardId` | Required link to source timecard |
| `BaseSalarySnapshot` | Salary at processing time |
| `LateDeduction` / `AbsenceDeduction` | From timecard metrics |
| `OvertimePay` | From approved overtime hours |
| `NetSalary` | Final computed amount |

### LeaveRequests
Multi-stage workflow: `Pending` → `ManagerApproved` → `HRApproved` (or `Rejected` / `Cancelled`). Overlap detection uses `StartDate`, `EndDate`, and active statuses.

## Indexes & Constraints

| Table | Constraint |
|-------|------------|
| `Departments` | Unique `Code` |
| `Employees` | Unique `EmployeeNumber`, unique `UserId` |
| `AttendanceRecords` | Unique `(EmployeeId, WorkDate)` |
| `Timecards` | Unique `(EmployeeId, Year, Month)` |
| `PayrollRecords` | Unique `(EmployeeId, Year, Month)`, unique `TimecardId` |

## Solution Structure

```
HRManagementSystem/
├── HRManagementSystem.Domain/       # Entities, enums, Identity user, role constants
├── HRManagementSystem.Repository/   # DbContext, EF configurations, repositories
├── HRManagementSystem.Service/      # Business rules and workflows
└── HRManagementSystem.Web/          # ASP.NET Core MVC + Identity UI
```

## Database Commands

Apply migrations (from solution root):

```bash
dotnet ef migrations add InitialCreate --project HRManagementSystem.Repository --startup-project HRManagementSystem.Web
dotnet ef database update --project HRManagementSystem.Repository --startup-project HRManagementSystem.Web
```

Default connection string uses **LocalDB** (`HRManagementSystem4Db`). Update `appsettings.json` for your SQL Server instance.
