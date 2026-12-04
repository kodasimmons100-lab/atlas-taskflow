# Atlas TaskFlow release notes

## Version 1.0.0

**Release date:** set when it is published to Azure (see [PLAN-005](../roadmap/plans/PLAN-005-version-1-release.md)).
Built and tested 2026-12-04.
**Live app:** <https://atlas-taskflow-koda-d8gjabatgvatgtcj.northcentralus-01.azurewebsites.net>
**Code:** <https://github.com/kodasimmons100-lab/atlas-taskflow>
**Decision:** GO WITH KNOWN ISSUES (recommended; the release decision is Koda's)

Atlas TaskFlow is a task manager for small business teams. A team leader creates and assigns work and reviews it
before it's closed; team members see what's on their plate, pick up open work and submit their files for review.
Version 1.0 is the first release meant to be used, after four sprints of building (4 to 7).

### What's in Version 1.0

- **Accounts:** sign up, sign in and out, email confirmation, password reset, lockout after 5 wrong passwords.
- **Teams:** create a team, invite people by email address, switch between your teams without signing out, and give
  members manager permissions. Each team only ever sees its own work.
- **Tasks:** create, edit and delete; zero, one or many assignees; due dates; projects (each team gets a default
  "Tasks" project); a Not Assigned pool anyone can pick work up from.
- **The review workflow:** Not Assigned → Assigned → In Progress → Needs Review → Completed. Members submit their files,
  which moves the task to Needs Review and notifies the leader. Only leaders (and managers) can approve, or send the
  task back with feedback.
- **Dashboard:** my open tasks (updates by itself), the review queue, project progress, a calendar of due dates, and
  recent activity.
- **Discussion and files:** a comment thread on every task, reference files from the leader, and submitted
  deliverables (5 MB each).
- **Notifications:** a bell that updates every 15 seconds and a notifications page.
- **Data:** everything is saved in a database (SQL Server on a PC, SQLite on the live site) and survives restarts.

### Improved in Sprints 7 and 8

- **Faster dashboard with lots of work:** the automatically refreshing "My tasks" panel shows the 10 tasks due soonest
  with a link to the rest. With 1,000 tasks in a team, it went from 172 KB to 6.6 KB every 15 seconds, and the dashboard
  from 326 KB to 161 KB. Pages no longer load every person in the database.
- **Easier to investigate problems:** one log line per request (what, how long, which user), a start-up line with the
  version and settings, and 98% less log noise ([DR-0016](../roadmap/decisions/DR-0016-request-logging.md)).
- **Real email, ready to switch on:** add SMTP settings in Azure and confirmation and reset emails are sent
  ([DR-0017](../roadmap/decisions/DR-0017-smtp-email.md)).
- **Accessibility:** an automated WCAG 2 A/AA scan of 11 pages now finds no problems (the calendar works with screen
  readers, and faint grey text is darker).
- **Clearer messages:** an expired form and a too-large upload now say what happened and what to do.
- **One click, one action:** buttons are disabled after a form is sent, so a double click can't create two tasks.
- The footer shows the version.

### Bugs fixed

| ID | Bug | Fixed in |
| --- | --- | --- |
| D-08 | After the sign-in expired, a small sign-in form appeared inside the dashboard's "My tasks" panel | Sprint 7 |
| D-09 | A form sent after it had expired showed a blank page | Sprint 7 |
| D-10 | A too-large upload showed only "Something went wrong" | Sprint 7 |
| D-15 | Every attached file was listed as "0 B" | Sprint 8 |
| D-16 | The footer said "Sprint 6 build" | Sprint 8 |

The full list, including bugs fixed in Sprints 4 to 6, is in [TESTING.md](TESTING.md).

### Security

Passwords are stored only as salted hashes; the sign-in cookie is encrypted, HttpOnly, Secure and SameSite; every page
needs sign-in; leader actions are checked on the server; another team's records answer "not found"; all forms carry
anti-forgery tokens; browser protection headers are on every response. The logs never contain passwords, query
strings, form contents or one-time links. Details: [SECURITY.md](SECURITY.md).

### What to know

- The live sample accounts use a demo password given in the course submission (not on the site).
- On the Free plan the first visit after a quiet spell can take up to a minute.
- See [KNOWN-ISSUES.md](KNOWN-ISSUES.md) for everything that's not there yet, especially KI-01 (email).

### Known issues

12 known issues, none critical; the main ones are KI-01 (no real email until SMTP is configured), KI-03 (one SQLite
file without automatic backups) and KI-07 (no way to remove someone from a team). Full list:
[KNOWN-ISSUES.md](KNOWN-ISSUES.md).

### Ideas for Version 2.0

- Remove people from a team, delete an account, and two-step sign-in.
- Azure SQL with backups (or a paid plan with Always On), and files in Blob Storage.
- Application Insights with an alert when errors or slow pages appear.
- Paging and search for long task lists; each team's own time zone.
- Instant updates with SignalR instead of 15-second polling.

## Earlier builds

Sprints 4 to 6 were course builds, not releases. Their changes are in [CHANGELOG.md](../CHANGELOG.md).
