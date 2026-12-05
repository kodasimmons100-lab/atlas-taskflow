# Production readiness review (Sprint 7)

Question from the brief: **is Atlas ready for real users?** This file holds the evidence; the plan and its status are
in [PLAN-004](../roadmap/plans/PLAN-004-production-readiness.md). Reviewed 2026-12-04 against the Version 1.0.0 build.

## 1. Readiness checklist

| Area | Status | Evidence | Action needed |
| --- | --- | --- | --- |
| Reliability | Ready | 12 reliability checks in §2; 3 defects found and fixed (D-08, D-09, D-10); errors never show technical details | None for 1.0 |
| Observability | Ready | One log line per request with time and user, start-up line, Request ID on error pages matches the log, `/health` checks the database (§3, DR-0016) | Turn on **App Service logs** in Azure so the log is kept (Koda, 1 minute) |
| Performance | Ready | Every page under 20 ms with the sample data, under 160 ms (95th percentile) with 21,000 tasks after the fixes; live pages about 45 ms warm (§4) | Free-plan cold start (10 s measured) is a known issue (KI-02) |
| Usability | Needs Attention | Walkthrough of every main workflow with 21 screenshots, accessibility scan clean on 11 pages, 4 usability fixes (§5) | Observed test with a person who didn't build Atlas (Koda) |
| Configuration | Ready | Every environment difference is a setting; no secrets in the repo; start-up line shows what's on (§6) | Optional: SMTP settings for real email (KI-01) |
| Deployment | Needs Attention | Live Sprint 6 build smoke-tested 2026-12-04: 13 checks pass (§7) | Koda publishes 1.0, then the same smoke test is repeated |
| Documentation | Ready | User guide, developer guide, architecture, deployment, troubleshooting, known issues, release notes ([docs/README.md](README.md)) | Keep current (maintenance rules in docs/README.md) |
| Known issues | Ready | 12 known issues with impact and workaround, none critical ([KNOWN-ISSUES.md](KNOWN-ISSUES.md)) | None |

Unresolved risks: no real email on the live site until SMTP is configured (KI-01), a single SQLite file without
automatic backups (KI-03), and nobody is alerted when something fails; someone has to look at the log (§3).

## 2. Reliability

Failure points: the database (unreachable, or a save rejected), the sign-in (expired, or a stale form), the network
between the browser and the Free-plan server (cold start, slow responses), uploads (size), and people (invalid input,
repeated clicks, typing addresses they shouldn't).

| ID | Check | How | Result |
| --- | --- | --- | --- |
| RT-01 | Invalid input: empty title, past due date, unknown status | Tests and walkthrough (U06) | Pass: plain messages next to the fields; nothing saved |
| RT-02 | Missing required information: submit work with no file, request changes with no feedback | Tests | Pass: refused with a message |
| RT-03 | Database unreachable | Test (Sprint 5) | Pass: 503 "Atlas can't reach its database right now", no details, nothing half-saved |
| RT-04 | Save rejected by the database (duplicate, or changed by someone else) | Tests (Sprint 5) | Pass: message on the same page, nothing saved |
| RT-05 | Repeated submission: double-click **Create task** | Browser script, before and after | Pass both times (one task); the browser cancels the first navigation. A one-submit guard was added anyway, because on a slow Free-plan server two requests can both arrive |
| RT-06 | Sign-in expires while the dashboard is open | Browser script clears the cookies of an open dashboard | **Failed** before: a sign-in form appeared inside the "My tasks" panel (D-08, Figure S7-01). Fixed: the page goes to the sign-in page and back afterwards (S7-02) |
| RT-07 | A form sent after it expired (signed in again in another tab) | Test R04 and browser script | **Failed** before: blank page (D-09, S7-03). Fixed: "That form had expired" with what to do (S7-04) |
| RT-08 | Upload over the limit | Test R05 | **Weak** before: "Something went wrong". Fixed: says the limits (5 MB, 5 files) |
| RT-09 | Unauthorized action: a member opens `/Tasks/Create`, approves a task, opens another team's task | 41 security tests (Sprint 6), walkthrough U11 and U20 | Pass: 403 page, block message, 404 for other teams |
| RT-10 | Unexpected navigation: a task id that doesn't exist, a made-up address | Tests, walkthrough U19 | Pass: friendly 404 |
| RT-11 | Application restart | Restart test (Sprint 5); app restarted between every scripted run here | Pass: all data still there |
| RT-12 | Mail server down when SMTP is configured | Test R10 | Pass: sign-up completes, the failure is logged |

Errors never expose technical details: Production uses the friendly error page (with only a Request ID), and the 400,
403, 404, 413 and 503 pages are plain-language. Improvements this sprint: D-08, D-09, D-10 and the one-submit guard.

## 3. Observability

**What we need when something goes wrong:** what the person was doing (page and action), when, who, what the server
answered and how long it took, and the error itself. **Running vs observable:** a running app answers requests; an
observable app also tells us what it's doing, so a problem can be noticed and explained without guessing.

What Atlas 1.0 records ([DR-0016](../roadmap/decisions/DR-0016-request-logging.md)):

```
2026-12-04 03:33:16 info: AtlasTaskFlow[0] Atlas TaskFlow 1.0.0 starting. Environment: Production. Database: SQLite. Email: log only. Sample accounts: on.
2026-12-04 03:33:24 info: AtlasTaskFlow.Diagnostics.RequestLogMiddleware[0] => SpanId:320ce2affc077d9f, TraceId:54dfa6075530b7728a870f93d9158c31, ... POST /Account/SignIn responded 302 in 172 ms (user 1)
2026-12-04 03:33:24 info: AtlasTaskFlow.Diagnostics.RequestLogMiddleware[0] => ... GET / responded 200 in 454 ms (user 1)
```

- One line per request; slow (over 1 s) or failed (5xx) requests are warnings.
- Sign-ins, failed sign-ins, lockouts, new accounts, password resets, rejected saves and email failures have their
  own lines (no passwords or links).
- The error page's Request ID contains the TraceId, so a user's report can be found in the log.
- Before the fix, one performance run wrote 13,305 log lines (every SQL command); now 275 (D-13).

| Question | Answer |
| --- | --- |
| If Atlas fails, how would we know? | `/health` turns Unhealthy (Azure's health check can restart the app); users see a Request ID; warnings in the log stream. Nobody is alerted automatically yet (Version 2.0: Application Insights alerts). |
| What helps diagnose it? | The request line (path, status, time, user), the error with its Request ID, and the start-up line showing the version and settings. |
| Where do we look? | Azure portal > the web app > **Log stream** (after turning on App Service logs), or the Kudu console's `LogFiles` folder. On a PC, Visual Studio's Output window. |
| User problem or app problem? | 4xx lines (400, 403, 404) are user-side: an expired form, no permission, a wrong address. 5xx lines and Unhealthy are the app's. |
| Are important services working? | `/health` checks the app and the database; the start-up line says whether email and sample accounts are on. |

## 4. Performance

**Operations that matter most:** the dashboard (first page after sign-in), the two requests every open dashboard sends
every 15 seconds (My tasks panel, bell count), the task lists, a task page, and the new-task form.

**Method:** `tests/perf/measure.mjs` signs in as Sarah and requests each page 30 times after 3 warm-ups, against a
local Production build on SQLite (the live site's engine), first with the sample data and then with a large made-up
data set from `tests/perf/seed_load_data.py` (2,000 people, 102 teams, 21,000 tasks, 1,000 of them in Sarah's team, 500
notifications). Times are median / 95th percentile server response; size is the HTML sent.

| Page | Data | Before: time | Before: size | After: time | After: size |
| --- | --- | --- | --- | --- | --- |
| Dashboard | sample | 13.5 / 19 ms | 18.1 KB | 11.3 / 16.7 ms | 18.1 KB |
| My tasks panel (every 15 s) | sample | 6.9 / 9 ms | 0.2 KB | 5.8 / 7.9 ms | 0.2 KB |
| Task details | sample | 9.6 / 10.7 ms | 10.2 KB | 8.4 / 12 ms | 10.2 KB |
| Dashboard | large | 146.1 / 193.1 ms | 326.3 KB | 99.9 / 154.6 ms | 161 KB |
| My tasks panel (every 15 s) | large | 41.3 / 80 ms | **172 KB** | 29.9 / 41.6 ms | **6.6 KB** |
| Bell count (every 15 s) | large | 3.6 / 4.3 ms | 0 KB | 4.2 / 5.5 ms | 0 KB |
| Tasks: all | large | 49 / 213 ms | 596.8 KB | 57.4 / 118.8 ms | 596.8 KB |
| Task details | large | 14.4 / 17.4 ms | 10.2 KB | 6.5 / 11.5 ms | 10.2 KB |
| Project board | large | 32.5 / 51.9 ms | 180.1 KB | 27.3 / 39.3 ms | 180.1 KB |
| New task form | large | 11.1 / 17.3 ms | 9 KB | 5.5 / 10.1 ms | 9 KB |

**What we found:** with the sample data nothing is slow. With a lot of data, the polled panel re-sent Sarah's whole
task list (172 KB, a panel 39,000 pixels tall, Figure S7-05) every 15 seconds, and pages loaded all 2,000 people in the
database to show a handful of names. **What we changed:** the panel shows the 10 tasks due soonest with a link to the
rest (S7-06), filtered in the database, and pages load only the team's people (D-11, D-12). **Did it help?** The panel
is 96% smaller and 28% faster, the dashboard half the size and 32% faster, task pages twice as fast. "All tasks" is still
600 KB with 1,000 tasks, because lists aren't paged (KI-04); a small business team won't come close.

**On the live site** (Sprint 6 build, Free F1 plan, measured from Koda's PC on 2026-12-04): the first request after
idling took **10.2 s** (cold start, KI-02); after that every page answered in 40 to 47 ms (median of 6, network
included), and the 15-second polls in about 40 ms.

## 5. Usability

**Walkthrough (evidence-based heuristic review).** Every main workflow was run as the leader and as a member with a
browser script, with 21 screenshots ([screenshots/v1](screenshots/v1)). Steps counted from the dashboard:

| Workflow | Steps | Observation |
| --- | --- | --- |
| Leader creates and assigns a task | **+ New task**, fill in, **Create task** (2 clicks + form) | Clear. Due date defaults to a week ahead; a past date is refused with a plain message |
| Member finds new work | Bell shows a count; task is first in **My tasks** | Clear; the bell and panel update without refreshing |
| Member starts and submits | Open task, **Start working**, choose file, **Submit files** (4 clicks) | Clear; the page says what happens next ("waiting for a Team Leader to review") |
| Leader reviews | Task is in **Review queue** on the dashboard; open, **Approve and complete** (2 clicks) | Clear |
| Member tries to approve | Chooses Completed, **Update status** | Refused with "Only Team Leaders can mark tasks as Completed.", which is also written under the menu. Kept as designed (US-09 acceptance criteria) |
| Switch team | **Team** badge, choose team (2 clicks) | The badge always shows the current team |

Problems found and fixed: the sign-in form inside the panel (D-08), a blank page for expired forms (D-09), a 39,000-pixel
"My tasks" panel with lots of work (D-11), and every file listed as 0 B (D-15). An accessibility scan (axe-core, WCAG 2 A
and AA) of 11 pages found 6 problems, all fixed in Sprint 8 (D-14). Remaining: a brand-new user on the live site can't
confirm their email (KI-01).

**Observed usability test with a person who didn't build Atlas:** to be run by Koda; the script and observation form
are in the Assignment 7 package. Results will be added here.

## 6. Configuration and environment

| Setting | Developer PC (Development) | Live site (Production) | Where it's set |
| --- | --- | --- | --- |
| `ASPNETCORE_ENVIRONMENT` | Development | Production | launchSettings.json / App Service default |
| `Database:Provider` | SqlServer (LocalDB) | Sqlite | appsettings.Development.json / appsettings.json |
| `ConnectionStrings:DefaultConnection` | LocalDB | not set: `/home/data/atlas-taskflow.db` | appsettings.Development.json / default |
| `DemoAccounts:Password` | `AtlasDemo2026` (public, on purpose) | secret, App Service setting | appsettings.Development.json / Azure |
| `Email:Smtp:*`, `Email:From` | not set: emails go to `/dev/mailbox` | not set yet (KI-01): emails are only noted in the log | Azure, when Koda chooses |
| `Atlas:SlowRequestMs` | 1000 | 1000 | appsettings.json |
| Logging | Information, SQL at Warning | same | appsettings.json |
| Error pages | developer error page | friendly page with Request ID | Program.cs by environment |
| HSTS, `/dev/mailbox` | off, on | on, off (404) | Program.cs / DevController by environment |

Fixed values that stay in code on purpose: the password rules, lockout (5 tries, 15 minutes), the 8-hour sign-in,
the upload limits (5 MB, 5 files) and the 15-second refresh. They are product rules, not environment differences, and
are the same everywhere. Sensitive values (demo password, SMTP password, any connection string with a password) are
never in the repo; `appsettings.json` says so in a comment. The start-up line shows which settings are on without
showing their values (test R02).

## 7. Deployment verification

The live site was smoke-tested on 2026-12-04 from Koda's PC (built-in browser), running the Sprint 6 build:

| Check | Expected | Result |
| --- | --- | --- |
| `/health` (first request, cold) | 200 Healthy | Pass, 10.2 s (cold start) |
| `/health` (warm) | 200 Healthy | Pass, 104 ms |
| `/Account/SignIn` | 200 | Pass |
| `/Tasks` signed out | sent to sign-in | Pass |
| `/dev/mailbox` | 404 (PC only) | Pass |
| Sign in as Sarah with the live demo password | dashboard | Pass |
| `/`, `/Tasks`, `/Projects`, `/Team`, `/Tasks/Create` | 200 | Pass (40 to 47 ms) |
| `/Home/MyTasksPanel`, `/Notifications/Summary` | 200 | Pass |
| `/Tasks/Details/999999` | 404 | Pass |
| Sign out | sign-in page | Pass |

Dependencies: the App Service and its `/home` disk (the SQLite file); nothing else. No deployment problems were found.
The footer still read "Sprint 6 build", which confirms 1.0 isn't published yet: **Koda publishes 1.0 from Visual
Studio**, then the same checks are repeated and the footer must read "Version 1.0.0".

## 8. Known issues and operational risks

See [KNOWN-ISSUES.md](KNOWN-ISSUES.md): 12 issues, none blocking. Operational risks: losing the single SQLite file
(KI-03, mitigated by downloading it now and then), nobody noticing an outage (no alerts; check `/health` before demos),
the Free plan's cold start (KI-02) and its daily CPU quota.

## 9. Readiness recommendation

**🟡 Release Ready With Known Issues.** The core workflow works on the PC and the live site, is covered by 108 passing
automated tests, survives restarts, enforces team roles and isolation on the server, handles bad input and failures
with plain messages, and is now observable and measured. The remaining issues are documented, have workarounds, and
none stops a team from doing its work; the most important (KI-01, email) is fixed by configuration. It is not "Release
Ready" without qualification because of KI-01 and KI-03, and because the observed usability test is still to come.
