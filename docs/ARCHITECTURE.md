# Atlas TaskFlow architecture

Version 1.0. The Sprint 3 design chose an ASP.NET Core web app on Azure App Service with a relational database
([DR-0001](../roadmap/decisions/DR-0001-csharp-and-azure.md)); this is what was built.

![Architecture diagram](architecture.png)

## Components

| Layer | What it is | Main parts |
| --- | --- | --- |
| User interface | Server-rendered Razor pages with Bootstrap 5.3; works on phones. A small script keeps the bell and "My tasks" current by polling every 15 seconds ([DR-0003](../roadmap/decisions/DR-0003-polling-for-live-updates.md)) and stops double submits | `Views/`, `wwwroot/` |
| Request pipeline | HTTPS, HSTS, security headers, request logging, authentication, authorization, anti-forgery checks, friendly error pages | `Program.cs`, `Diagnostics/` |
| Presentation | MVC controllers: one per area of the app. They read the request, call the services and pick a view | `Controllers/` |
| Application logic | All business rules in one service, so every page and button follows the same rules; plus who the current user is and which team they are in | `TaskWorkflowService`, `CurrentUserContext` |
| Data access | One store class over Entity Framework Core 8; one save per user action | `AtlasStore`, `Data/` |
| Database | SQLite on the live site ([DR-0010](../roadmap/decisions/DR-0010-sqlite-on-live-site.md)), SQL Server LocalDB on a PC, the same schema through migrations for each | `Data/Migrations/`, [DATA-MODEL.md](DATA-MODEL.md) |
| Authentication | ASP.NET Core Identity: accounts in the Atlas database, hashed passwords, lockout, email tokens, encrypted cookie ([DR-0011](../roadmap/decisions/DR-0011-identity-accounts.md)) | `Security/`, `AccountController` |
| Authorization | Sign-in required everywhere; `TeamManager` and `TeamLeader` policies; checks repeated in the workflow service; other teams' records answer 404 ([DR-0012](../roadmap/decisions/DR-0012-team-role-authorization.md)) | `TeamPermissions`, [SECURITY.md](SECURITY.md) |
| Email | SMTP when configured, otherwise the log ([DR-0017](../roadmap/decisions/DR-0017-smtp-email.md)) | `SmtpEmailSender`, `LogEmailSender` |
| Hosting | Azure App Service, Linux, .NET 8, Free F1, one instance, North Central US. Data on the persistent `/home` disk | [DEPLOYMENT.md](DEPLOYMENT.md) |
| Observability | One log line per request, start-up line, `/health` (app and database) ([DR-0016](../roadmap/decisions/DR-0016-request-logging.md)) | App Service log stream |

## How a request flows

Example: Marcus clicks **Submit files** on a task.

1. The browser posts the form over HTTPS with the sign-in cookie and the anti-forgery token.
2. The pipeline checks HTTPS, then authentication (the cookie identifies Marcus's account), then authorization (he is
   signed in; Submit needs no leader policy), then the anti-forgery token.
3. `TasksController.Submit` reads the files. `CurrentUserContext` has worked out that Marcus is in Brightside Marketing as
   a Team Member.
4. `TaskWorkflowService.SubmitForReview` checks the rules: the task is in his team, he is assigned, it's In Progress, the
   files are 1 to 5 and under 5 MB each. It stages the files, a comment, the status change to Needs Review, a
   notification for the leader and an activity line.
5. `AtlasStore.SaveChanges` saves them all in one transaction.
6. The controller redirects to the task page with "Work submitted...". The request log writes
   `POST /Tasks/Submit/12 responded 302 in 41 ms (user 2)`.
7. Within 15 seconds Sarah's bell, polling `/Notifications/Summary`, shows the new notification.

If a rule fails, the service returns a message and nothing is saved; if the database fails, the user sees a plain
message and the details go to the log.

## Multi-tenancy

Every team's data hangs off its `TeamId` (through projects for tasks). Every query for team data filters by the active
team, which `CurrentUserContext` only accepts if the person belongs to it. That is how "each team only sees its own
work" is enforced, and the security tests try to break it from the outside.

## Where the design changed

The main differences from the Sprint 3 design (polling instead of SignalR, files in the database instead of Blob
Storage, SQLite on the live site, in-app invitations) are listed with reasons in the [README](../README.md#where-the-implementation-differs-from-the-design)
and the decision records.
