# Atlas TaskFlow developer guide

For a developer who needs to run, understand, change or maintain Atlas TaskFlow 1.0. How the parts fit together is in
[ARCHITECTURE.md](ARCHITECTURE.md); deploying is in [DEPLOYMENT.md](DEPLOYMENT.md).

## 1. Set up and run it locally

**You need:** Windows with [Visual Studio 2022](https://visualstudio.microsoft.com/) and the **ASP.NET and web
development** workload (it brings the .NET 8 SDK and SQL Server LocalDB), and Git. On macOS or Linux, install the
[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and use SQLite (below) or a SQL Server container.

```bash
git clone https://github.com/kodasimmons100-lab/atlas-taskflow.git
cd atlas-taskflow
dotnet run --project src/AtlasTaskFlow     # or open AtlasTaskFlow.sln in Visual Studio and press F5
```

On first start the app creates the `AtlasTaskFlow` LocalDB database, adds the sample teams (Brightside Marketing and
Corner Bakery Co.) and gives the sample people accounts with the password `AtlasDemo2026` (from
`appsettings.Development.json`; it's public on purpose and only for the PC).

**Check that it works:** open the URL it prints (for example `https://localhost:7232`). You should see the sign-in page.
Sign in as `sarah@brightside.example` and see her dashboard; `/health` should say `Healthy`; `/dev/mailbox` shows the
emails Atlas would have sent.

**Without LocalDB** (macOS, Linux): set two environment variables, `Database__Provider=Sqlite` and optionally
`ConnectionStrings__DefaultConnection="Data Source=atlas.db"`.

**Tests:** `dotnet test` runs all 108. Each integration test creates and drops its own SQL Server database (LocalDB by
default; set `ATLAS_TEST_SQLSERVER` to a connection string without a database name for another server, as CI does).
Before every commit also run `python3 scripts/roadmap-lint.py` (see [CLAUDE.md](../CLAUDE.md)).

## 2. Application structure

ASP.NET Core 8 MVC: models, controllers and Razor views with a shared layout.

```
src/AtlasTaskFlow/
  Program.cs     Start-up: services, sign-in, authorization, logging, error pages, the request pipeline
  Models/        Domain classes (TaskItem, Project, Team, TeamMember, User, Comment, Attachment, Notification,
                 ActivityEntry, TeamInvitation) and the view models for the pages
  Data/          AtlasDbContext (EF Core mapping) and SqliteAtlasDbContext, Migrations/ (SQL Server) and
                 Migrations/Sqlite/, DatabaseSetup (which engine), DataErrorFilter and DataErrors (database failures)
  Services/      AtlasStore (all reads and writes), TaskWorkflowService (the business rules), CurrentUserContext (who
                 and which team), SeedData (sample teams)
  Security/      AtlasAccount (the Identity account), AtlasClaimsFactory, TeamPermissions (policies), DemoAccounts,
                 LogEmailSender and SmtpEmailSender
  Diagnostics/   RequestLogMiddleware (one log line per request), AppInfo (the version)
  Controllers/   Account, Workspace (My teams), Home (dashboard), Tasks, Projects, Team, Notifications, Dev (PC-only
                 mailbox), Error
  Views/         Razor pages; Shared/_Layout.cshtml is the frame of every page
  wwwroot/       site.css, site.js (polling, one-submit guard), Bootstrap 5.3, jQuery validation
tests/AtlasTaskFlow.Tests/   xUnit: workflow unit tests, whole-app integration tests over HTTP, data, security,
                             readiness and SQLite tests
tests/perf/                  The Sprint 7 performance check (data generator and timing script)
```

## 3. Major components

| Component | Responsibility | Notes |
| --- | --- | --- |
| Controllers | Turn a web request into a call on the services and choose a page | Thin. Team pages inherit `AtlasController`, which sends people without a team to My teams and loads the team's people and projects once per request |
| `TaskWorkflowService` | Every rule: who may create, assign, start, submit, approve, send back, comment, pick up; status transitions; file limits; notifications and activity lines | Returns a `WorkflowResult` (success or a message for the user). Unit-tested without a database |
| `AtlasStore` | All database reads and writes through EF Core | Writes are staged and saved once per user action (one transaction), [DR-0008](../roadmap/decisions/DR-0008-migrate-and-save-per-action.md) |
| `CurrentUserContext` | The signed-in person, their teams, the active team and their role in it | The person comes only from the encrypted sign-in cookie; the team cookie is accepted only for a team they belong to |
| `TeamPermissions` | `TeamManager` and `TeamLeader` authorization policies | Checked before an action runs; the workflow service checks again |
| `DataErrorFilter` / `ErrorController` | Friendly messages for rejected saves; error pages for 400/403/404/413/500/503 | No technical details ever reach the user |
| `RequestLogMiddleware` | One log line per request | [DR-0016](../roadmap/decisions/DR-0016-request-logging.md) |
| `IEmailSender` | Account emails | `SmtpEmailSender` if `Email:Smtp:Host` is set, otherwise `LogEmailSender` ([DR-0017](../roadmap/decisions/DR-0017-smtp-email.md)) |

## 4. Important models

`Team` has `TeamMember`s (each with a `Role`, Leader or Member, and `HasManagerPermissions`) and `Project`s. A
`Project` has `TaskItem`s (named `TaskItem` to avoid .NET's `Task`, [DR-0005](../roadmap/decisions/DR-0005-taskitem-name.md)).
A task has a `TaskItemStatus`, a due date, zero or more assignees (the `TaskAssignees` table), `Comment`s and
`Attachment`s (reference files or deliverables, stored in the database). `Notification`s belong to a person in a team;
`ActivityEntry` lines feed the dashboard. `User` is the Atlas person; `AtlasAccount` is their Identity sign-in account,
linked by `UserId`. Tables, keys and constraints: [DATA-MODEL.md](DATA-MODEL.md).

## 5. Data access and persistence

Entity Framework Core 8. The engine is chosen by `Database:Provider`: **SqlServer** (LocalDB on a PC, or Azure SQL) or
**Sqlite** (the live site, [DR-0010](../roadmap/decisions/DR-0010-sqlite-on-live-site.md)). Each engine has its own
migrations. On start the app applies new migrations, seeds an empty database and creates missing sample accounts.

To change the schema, change the model and `AtlasDbContext`, then add a migration for **both** engines:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/AtlasTaskFlow --context AtlasDbContext --output-dir Data/Migrations
dotnet ef migrations add <Name> --project src/AtlasTaskFlow --context SqliteAtlasDbContext --output-dir Data/Migrations/Sqlite
```

Read only what a page needs: filter in the query rather than in memory, and don't load file contents for lists (see
`GetAttachments` and `GetOpenTasksForUser`).

## 6. Authentication and authorization

ASP.NET Core Identity accounts in the same database ([DR-0011](../roadmap/decisions/DR-0011-identity-accounts.md)):
hashed passwords, lockout, email confirmation and reset tokens, an encrypted cookie. A fallback policy requires sign-in
everywhere; pages that must be public are marked `[AllowAnonymous]`. Leader and manager actions carry
`[Authorize(Policy = TeamPermissions.Leader/Manager)]`, and `TaskWorkflowService` repeats the check. Records of another
team answer 404 ([DR-0012](../roadmap/decisions/DR-0012-team-role-authorization.md)). Every form post needs an
anti-forgery token (a global filter). Full design and test matrix: [SECURITY.md](SECURITY.md).

**When you add a page:** inherit `AtlasController` for team pages; look records up through the team (as
`TasksController.FindTask` does); add a policy if only leaders or managers may use it; add a test from the refused side.

## 7. Dependencies

| Package | Why |
| --- | --- |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore 8.0.11 | Accounts and sign-in |
| Microsoft.EntityFrameworkCore.SqlServer / .Sqlite 8.0.11 | The two database engines |
| Microsoft.EntityFrameworkCore.Design 8.0.11 | Migrations tooling (build time only) |
| Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore 8.0.11 | `/health` checks the database |
| Bootstrap 5.3, jQuery, jQuery Validation (in wwwroot/lib) | Layout and client-side form checks |
| xUnit, Microsoft.AspNetCore.Mvc.Testing (tests) | Unit and whole-app tests |

## 8. Configuration

All settings are in `appsettings.json` (shared), `appsettings.Development.json` (PC) and, on Azure, App Service settings
(which win). The table of what differs between the PC and the live site is in
[PRODUCTION-READINESS.md](PRODUCTION-READINESS.md) §6. Never commit a password or a connection string with a password;
put it in an App Service setting or in your own user secrets (`dotnet user-secrets`).

## 9. Source control

- Repository: <https://github.com/kodasimmons100-lab/atlas-taskflow>. `main` is what's released; work happens on a
  branch and arrives through a pull request.
- Commit messages: a short summary line in the imperative, then why the change was made.
- Before every commit: `dotnet test` passes and `python3 scripts/roadmap-lint.py` says `roadmap ok`. CI runs both on
  every push and pull request (`.github/workflows/azure-deploy.yml`).
- Record significant technical choices as decision records in `roadmap/decisions/` and notable changes in
  `CHANGELOG.md`; update the documents listed in [README.md](README.md#keeping-the-documentation-current).
