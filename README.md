# HR Management System

ASP.NET Core MVC graduation project implementing a Human Resources Management System with Clean Architecture, SQL Server, and role-based security.

## Projects

| Project | Layer |
|---------|-------|
| `HRManagementSystem.Domain` | Entities, enums, Identity user model |
| `HRManagementSystem.Repository` | EF Core data access, repositories |
| `HRManagementSystem.Service` | Business logic and workflows |
| `HRManagementSystem.Web` | MVC web application |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server or LocalDB

## Getting Started

```bash
dotnet restore
dotnet ef database update --project HRManagementSystem.Repository --startup-project HRManagementSystem.Web
dotnet run --project HRManagementSystem.Web
```

See [docs/DATABASE_ERD.md](docs/DATABASE_ERD.md) for the full entity design and relationship documentation.

## Initial Accounts

| Role | Email | Password |
|------|-------|----------|
| Admin | admin@company.com | Set with `InitialUsers:Admin:Password` |
| HR | hr@company.com | Set with `InitialUsers:HR:Password` |
| Manager | manager@company.com | Set with `InitialUsers:Manager:Password` |
| Employee | employee@company.com | Set with `InitialUsers:Employee:Password` |

Set each first-run password in .NET user secrets (from the Web project directory):

```powershell
dotnet user-secrets init
dotnet user-secrets set "InitialUsers:Admin:Password" "Choose-a-unique-strong-password"
dotnet user-secrets set "InitialUsers:HR:Password" "Choose-a-unique-strong-password"
dotnet user-secrets set "InitialUsers:Manager:Password" "Choose-a-unique-strong-password"
dotnet user-secrets set "InitialUsers:Employee:Password" "Choose-a-unique-strong-password"
```

The app creates only missing accounts. It does not reset existing passwords or delete database records. Never reset a production database just to recreate users; use the account recovery or admin user-management workflow instead.

## Install on Desktop

Run the web app on an HTTPS host, then open its address in Microsoft Edge or Google Chrome. Choose the Install app button in the address bar (or the browser menu's **Apps → Install this site as an app**). HRnexG then opens in its own desktop window. The installable web app requires HTTPS, except for local development on `localhost`.

## Roles

- **Admin** — full system access
- **HR** — workforce and payroll operations
- **Manager** — department leave approvals
- **Employee** — self-service portal
