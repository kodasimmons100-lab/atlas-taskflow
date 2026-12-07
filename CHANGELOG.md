# Changelog

Notable changes to Atlas TaskFlow and its roadmap, newest first.

## 2026-12-07

### Removed
- Owner rulings: `roadmap/rulings/` (its index and OV-001 to OV-010) and every link to them. `CLAUDE.md` now says not
  to keep rulings, and `scripts/roadmap-lint.py` fails if `roadmap/rulings/` comes back.

## 2026-12-04

### Added (Sprint 7: production readiness)
- One log line per request (method, path, status, time, user), a start-up line with the version and settings, and UTC
  time stamps with the request ids (DR-0016).
- Real email through any SMTP server when `Email:Smtp:Host` is set; otherwise emails still go to the log (DR-0017).
- One submission per form: buttons are disabled after the first click.
- Plain-language 400 ("That form had expired") and 413 ("Those files are too large") pages.
- Performance check tools in `tests/perf/` and the readiness review [PRODUCTION-READINESS.md](docs/PRODUCTION-READINESS.md).
- 12 new tests (R01 to R12), 108 in total.

### Added (Sprint 8: Version 1.0)
- Version 1.0.0, shown in the footer and the log.
- Documentation set: user guide, developer guide, architecture with diagram, troubleshooting, known issues, release
  notes, the docs index with maintenance rules; DEPLOYMENT.md covers Visual Studio publishing, SMTP, logs, the smoke test
  and backups; TESTING.md has the Version 1.0 test plan, cases, defects and summary.
- 21 walkthrough screenshots in `docs/screenshots/v1`.

### Changed
- The dashboard's "My tasks" panel shows the 10 tasks due soonest with a link to the rest, and is filtered in the
  database; pages load only the current team's people (dev log §12).
- SQL commands are no longer written to the normal log (dev log §13).
- Accessibility: the calendar is a labelled group with spoken dates, and grey text and outline buttons meet WCAG AA
  contrast (dev log §15).
- PLAN-003 and PLAN-004 are `REVIEW`, PLAN-005 is `ACTIVE`, new PLAN-006 for Assignments 9 to 13.

### Fixed
- The sign-in page appeared inside the dashboard panel after the sign-in expired (dev log §10).
- A form sent after it had expired showed a blank page (dev log §11).
- Every attached file was listed as "0 B" (dev log §14).

## 2026-11-09

### Added (Sprint 6)
- Sign-up, sign-in, sign-out, email confirmation and password reset with ASP.NET Core Identity: hashed passwords, a
  password policy, lockout after 5 wrong passwords, and an `HttpOnly`/`Secure`/`SameSite` sign-in cookie (DR-0011).
- Every page requires sign-in except the account pages, error pages and `/health`.
- `TeamManager` and `TeamLeader` authorization policies on every manager and leader action, with a "not allowed" (403)
  page; the workflow service still checks too. Other teams' records answer 404 (DR-0012).
- Team creation and email-address invitations accepted on a new "My teams" page (DR-0014).
- Account emails go to a log, and on a developer PC to a developer mailbox page (DR-0013).
- Sample people get accounts with a demo password from configuration (DR-0015).
- SQLite support with its own migrations; the live site uses it so sign-in works there (DR-0010).
- Browser security headers (`nosniff`, no framing, referrer policy).
- 42 new tests (96 in total), and [SECURITY.md](docs/SECURITY.md) with the security test matrix. The smoke test now
  checks that team pages need sign-in and that the developer mailbox doesn't exist live.

### Changed
- PLAN-002 is `DONE`: Koda submitted and accepted Assignment 5. PLAN-003 is `ACTIVE`.
- DR-0004 ("Viewing as" switcher) is superseded by DR-0011 and the switcher is removed; DR-0009 is superseded by DR-0010.

### Fixed
- Signing up with the email of an existing person without an account could have linked to that person; sign-up now
  refuses it ([dev log](docs/DEV-LOG.md) §6).

## 2026-10-26

### Changed
- Azure for Students refused to create an Azure SQL server in any region, so Sprint 5 finishes on LocalDB and the live
  database moves to PLAN-004 (DR-0009). The live site stays on the Sprint 4 build for now.
- Koda's restart test on LocalDB passed and the Assignment 5 submission is complete; PLAN-002 is `REVIEW`.

## 2026-10-25

### Added (Sprint 5)
- Atlas stores its data in SQL Server through Entity Framework Core: ten tables, the first migration, and sample data
  added once to an empty database (DR-0006, DR-0008). Files are kept in the database (DR-0007).
- Friendly handling of database errors: a rejected save becomes a message on the page, and an unreachable database
  shows a 503 page without technical details. `/health` now checks the database.
- Tests run against real SQL Server (LocalDB locally, a container in CI); 10 new tests for CRUD, validation, errors and
  persistence after a restart. 54 tests in total.
- Docs: [DATA-MODEL.md](docs/DATA-MODEL.md), Azure SQL setup in DEPLOYMENT.md, Sprint 5 evidence in TESTING.md, dev log
  entries 3 to 5.

### Changed
- PLAN-001 is `DONE`: Assignment 4 was submitted. PLAN-002 is `ACTIVE` and now uses SQL Server with files kept in the
  database instead of Blob Storage.

### Added
- First Azure deployment, live at https://atlas-taskflow-koda-d8gjabatgvatgtcj.northcentralus-01.azurewebsites.net; smoke test passed.
- Azure App Service `atlas-taskflow-koda` (North Central US) and the GitHub deploy settings; PLAN-001 is `ACTIVE` again.
- Deployment guide notes on Azure for Students region and resource group limits.
- Roadmap system based on Yardgoat Caboose: `roadmap/ROADMAP.md`, plans PLAN-001 to PLAN-005, decision records
  DR-0001 to DR-0005, `CLAUDE.md` working rules, and `scripts/roadmap-lint.py`, which
  now runs in CI.
- Sprint 4 working application (PLAN-001), built in these commits:
  - `00e7324` Scaffold ASP.NET Core MVC app and xUnit test project
  - `21aed01` Domain models from the Sprint 3 data design
  - `9b50ead` In-memory store, sample data and task workflow rules, with unit tests
  - `c807c80` Dashboard, tasks, project boards, team and notifications screens
  - `998dd09` Integration tests
  - `1b4f71e` Azure deploy workflow, health check and project docs

### Fixed
- `998dd09` An unknown status value fell back to Not Assigned and unassigned the task ([dev log](docs/DEV-LOG.md) §1).
