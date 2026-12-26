# Employee Leave Management (.NET)

An ASP.NET Core MVC web app for managing employees, their vacation balances and leave requests,
with business rules per leave type and live updates across all open browsers using SignalR.

![.NET 8](https://img.shields.io/badge/.NET_8-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET_Core_MVC-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF_Core-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?style=flat-square&logo=microsoftsqlserver&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-512BD4?style=flat-square&logo=dotnet&logoColor=white)

## Features

- **Employees:** create, edit, search and view employees with their vacation balances and request history.
- **Leave requests:** days are counted as **working days**, skipping the configured weekend days.
  A request that exceeds the remaining balance is rejected with a clear message.
- **Rules per leave type (Strategy pattern):** for example, *Schedule* leave needs at least 3 days'
  advance notice, while other types only check the balance. New rules plug in through a factory.
- **Vacation types:** add or edit types with a default allowance; a new type automatically gets a
  balance row for every employee.
- **Configurable weekend days:** changed from a settings page and saved in one serializable transaction.
- **Real-time sync with SignalR:** new requests, balance changes, new or edited employees,
  vacation types and weekend days appear immediately in every open browser, with no refresh.
- **Optimistic concurrency:** balances carry a `RowVersion`; if two people edit the same employee,
  the second save is stopped and shown the latest data instead of silently overwriting it.
- **Automatic setup:** on startup the app applies EF Core migrations and seeds data from JSON files.

## Screenshots

| Employee search | Employee details, balances and history |
|---|---|
| ![Employee search](pics/image%20copy.png) | ![Employee details](pics/image%20copy%202.png) |

## Architecture

The solution is split into layers, each in its own project:

```
app1 (ASP.NET Core MVC)              controllers, Razor views, DTOs,
        |                            SignalR client (wwwroot/js/vacation-sync.js)
        v
EmployeeLeaveManagement.Services     business logic: EmployeeService, VacationRequestService,
        |                            validation strategies + factory, VacationHub, date calculator
        v
EmployeeLeaveManagement.Repository   AppDbContext, generic repository, migrations, data seeder
        |
        v
EmployeeLeaveManagement.Domain       entities: Employee, VacationType, VacationRequest,
                                     EmployeeVacationBalance, WeekendDay, Skill, GenderType
```

**Design patterns:** Strategy (leave validation), Factory (choosing the strategy), Repository,
dependency injection, and a SignalR hub for server-to-client broadcasts.

## Tech stack

| Layer | Technology |
|---|---|
| Web | C#, .NET 8, ASP.NET Core MVC, Razor views |
| Data | SQL Server, Entity Framework Core 8 (code-first migrations) |
| Real-time | ASP.NET Core SignalR |

## Getting started

### Prerequisites

- .NET 8 SDK
- SQL Server (local install or the official Docker image)

### 1. Configure the database

Set your own connection string in `src/app1/appsettings.json` (`ConnectionStrings:DefaultConnection`),
or keep it out of the file with user secrets:

```bash
cd src/app1
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=EmployeeLeaveManagement;User Id=sa;Password=<your-password>;TrustServerCertificate=True;"
```

### 2. Run

```bash
cd src/app1
dotnet run
```

The database is created, migrated and seeded automatically on the first run
(`src/app1/SeedData/*.json`: employees, vacation types, weekend days, skills, gender types).

To see the real-time updates, open the app in two browser windows: add a leave request in one,
and the balance changes in the other.

## Project structure

```
EmployeeLeaveManagement.sln
src/
├── app1/                                 MVC web app (Controllers, Views, Dtos, SeedData, wwwroot)
├── EmployeeLeaveManagement.Domain/       entities and the validation strategy interface
├── EmployeeLeaveManagement.Repository/   DbContext, repository, migrations, seeder
└── EmployeeLeaveManagement.Services/     services, strategies, factory, SignalR hub, helpers
pics/                                     screenshots
```
