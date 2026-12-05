# Testing evidence

How we know Atlas works, and how we know when it doesn't. Newest first: the Version 1.0 test plan and results, then the
evidence from each sprint.

# Version 1.0 (Sprints 7 and 8)

## 1. Test strategy

**Most important workflows** (from the Sprint 3 user journeys): a leader creates and assigns a task; a member finds,
starts and submits it; the leader approves it or sends it back; people sign in and only ever see their own team's work.

**Highest risks:** one team seeing or changing another team's data; a member doing a leader's action; losing data
(restart, failed save, half-saved actions); sign-in problems (expired sessions, stale forms, lockout); the live
environment differing from the PC (SQLite, Free-plan sleep, no email); slow pages as data grows.

| Type of testing | How | When |
| --- | --- | --- |
| Unit | xUnit on `TaskWorkflowService`, every rule, no database | Every build |
| Integration / functional | The whole app in memory, driven over HTTP like a browser, against a real SQL Server database per test | Every build (CI uses a SQL Server container) |
| Security | Every rule tested from the allowed and the refused side, including typed addresses and hand-made form posts | Every build |
| Persistence | Restart test; database-down test; rejected-save test; the SQLite start-up test | Every build; manual restart on the PC (Sprint 5) and live |
| Negative / edge | Empty, invalid, too-long, past, duplicate and unknown values; expired forms; oversized uploads; double clicks | Every build and browser scripts |
| Usability | Scripted walkthrough with screenshots, accessibility scan (axe-core), observed test with a person | Sprint 7 and 8 |
| Performance | `tests/perf/`: 30 timed requests per page, sample and large data | Sprint 7, before and after fixes |
| Reliability | Failure scenarios RT-01 to RT-12 ([PRODUCTION-READINESS.md](PRODUCTION-READINESS.md) §2) | Sprint 7 |
| Deployment | Post-deployment smoke test ([DEPLOYMENT.md](DEPLOYMENT.md)) | After every deployment |
| Regression | The full automated suite after every change; walkthrough again after UI fixes | Every change |

**Pass criteria:** an automated test passes when every assertion holds against a real database. A manual or scripted
check passes when what is seen matches the "expected" column exactly, including the wording of messages, and nothing
else changed (checked by reading the saved data again). A passing test is evidence, not proof that every case works.

## 2. Test cases

Automated tests are named in the Evidence column (`T:` unit, `A:` whole app, `S..` and `R..` security and readiness).
Screenshots `U..` are in [screenshots/v1](screenshots/v1). All results below are from the Version 1.0.0 build on
2026-12-04.

| ID | Feature / workflow | Steps | Expected | Actual | Status | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| F-01 | Sign in | Correct email and password | Own dashboard | As expected | Pass | S04, U03 |
| F-02 | Sign up and confirm email | Create account, open the link, create a team | Empty new team; can't see Brightside | As expected | Pass | S11, U02 |
| F-03 | Create and assign a task | Leader: New task, fill in, assign Marcus | Task saved, Marcus notified | As expected | Pass | A: CreateTask_WithValidInput_AppearsOnBoard, T: CreateTask_WithMultipleAssignees..., U04, U05 |
| F-04 | Edit a task | Change title and due date | New values saved | As expected | Pass | A: Update_EditTask_SavesNewValues |
| F-05 | Delete a task | Delete, confirm | Task, comments, files gone; notifications kept | As expected | Pass | A: Delete_RemovesTask... |
| F-06 | Not Assigned pool | Create with no assignee; member picks it up | Pool, then assigned to the member | As expected | Pass | T: CreateTask_WithoutAssignees..., PickUp_AssignsTaskToMember, U18 |
| F-07 | Submit work | Member: Start working, attach file, Submit files | Needs Review, leader notified | As expected | Pass | A: Member_SubmitsFiles..., T: MovingToNeedsReview_NotifiesLeader, U09, U10 |
| F-08 | Approve | Leader: Approve and complete | Completed, time recorded | As expected | Pass | A: Leader_ApprovesTaskInReview, U14 |
| F-09 | Request changes | Leader: Request changes with feedback | Back to In Progress with the feedback as a comment | As expected | Pass | T: RequestChanges_SendsBack... |
| F-10 | Discussion | Post a comment | Comment shown with name and time | As expected | Pass | A: Read_TaskDetailsShowSavedCommentAndFile |
| F-11 | Notifications | Bell count, open a notification | Count updates; opens the task; marked read | As expected | Pass | A: NotificationSummary_ReturnsUnreadCount, U08 |
| F-12 | Switch team | Marcus switches to Corner Bakery | Only Corner Bakery's tasks | As expected | Pass | A: SwitchingTeams_HidesOtherTeamsTasks, U12 |
| F-13 | Invite someone | Leader invites an email; that person accepts | Joins as Team Member | As expected | Pass | S26 |
| F-14 | Manager permissions | Leader makes Priya a manager | Priya can create and approve, not invite | As expected | Pass | S19, T: DelegatedManager_CanApprove |
| F-15 | Projects | Create a project; open its board | Saved; five status columns | As expected | Pass | A: CreateProject_IsSaved, U16 |
| F-16 | Dashboard | Open as leader and member | Counts, review queue, My tasks, projects, calendar, activity | As expected | Pass | A: Dashboard_ShowsCoreWidgets, U03, U07 |
| F-17 | Password reset | Forgot password, open link, new password | Can sign in with the new one; link works once | As expected | Pass | S14 |
| F-18 | Real email | SMTP configured; sign up | Confirmation email sent through SMTP | As expected | Pass | R09 |
| V-01 | Required title | Create with empty title | "Give the task a title."; nothing saved | As expected | Pass | A: CreateTask_WithoutTitle..., U06 |
| V-02 | Past / garbage due date | 2020-01-01; "not-a-date" | Refused with a message | As expected | Pass | A: CreateTask_WithPastDueDate..., CreateTask_WithGarbageDate... |
| V-03 | Too-long title | 101+ characters on edit | Refused, nothing changes | As expected | Pass | A: Update_TitleTooLong... |
| V-04 | Unknown status value | Post status=Banana | "That isn't a valid status." | As expected | Pass | A: InvalidStatusValue_IsHandled |
| V-05 | Submit without files / too large | No file; a 6 MB file | Refused with a message | As expected | Pass | T: SubmitForReview_WithoutFiles_Fails, ..._TooLargeFile_Fails |
| V-06 | Send back without feedback | Empty feedback | Refused | As expected | Pass | T: RequestChanges_WithoutFeedback_Fails |
| V-07 | Duplicate project name | Same name twice | Validation message | As expected | Pass | A: CreateProject_DuplicateName... |
| V-08 | Expired form | Post without a valid anti-forgery token | 400 "That form had expired" | **Blank page before the fix**; message after | Pass after fix (D-09) | R04, A: Post_WithoutAntiforgeryToken_IsRejected |
| V-09 | Upload over the request limit | 413 page | Explains 5 MB / 5 files | **"Something went wrong" before**; message after | Pass after fix (D-10) | R05 |
| V-10 | Double-click Create task | Double-click the button | One task | One task (before and after the guard) | Pass | Browser script RT-05 |
| V-11 | Weak password / existing person's email at sign-up | Sign up with "password"; with Sarah's email | Refused | As expected | Pass | S12, S13 |
| N-01 | Unknown task | `/Tasks/Details/999999` | Friendly 404 | As expected | Pass | A: UnknownTask_ShowsFriendly404, U19 |
| N-02 | Another team's task by id | Change the id in the address | 404, nothing revealed | As expected | Pass | S21, S22 |
| N-03 | Member opens a leader page | `/Tasks/Create` as Marcus | 403 page | As expected | Pass | S15, U20 |
| N-04 | Member posts a leader form directly | Hand-made POST | Blocked, nothing changes | As expected | Pass | S16, S17 |
| N-05 | Member marks Completed | Choose Completed | "Only Team Leaders can mark tasks as Completed." | As expected | Pass | A: Member_CannotComplete..., U11 |
| N-06 | Edited team cookie | Set atlas_team to another team | Ignored | As expected | Pass | S23 |
| N-07 | Signed-out post | POST without signing in | Sent to sign-in, nothing changes | As expected | Pass | S02 |
| P-01 | Data survives restart | Create, restart app, read | Still there | As expected | Pass | A: Persistence_TaskSurvivesAppRestart; Koda's LocalDB restart (Sprint 5) |
| P-02 | Database unavailable | Point at a server that doesn't exist | 503 page, no details | As expected | Pass | A: DatabaseUnavailable_ShowsFriendlyPage... |
| P-03 | Rejected save | Conflicting save | Message on the page; nothing saved | As expected | Pass | A: RejectedSave_BecomesFriendlyMessage... |
| P-04 | Live engine | Start the app on SQLite as the live site does | Migrates, sign-in works, pages protected | As expected | Pass | SqliteTests |
| P-05 | File sizes | Upload 3,000 bytes, view the list | "2 KB" | **"0 B" before the fix** | Pass after fix (D-15) | R12, U10 |
| RL-01 | Sign-in expires on an open dashboard | Clear cookies, wait for the poll | Sent to the sign-in page | **Sign-in form inside the panel before** | Pass after fix (D-08) | Browser script, S7-01/S7-02 |
| RL-02 | Mail server down | SMTP host refuses | Sign-up completes; error logged | As expected | Pass | R10 |
| O-01 | Request log | Open a page | One line with status, time, user; no query string | As expected | Pass | R01 |
| O-02 | Start-up line | Start with SMTP set | Version and settings, no secrets | As expected | Pass | R02 |
| O-03 | Quiet log | Start and open pages | No SQL commands | **110 at start-up before** | Pass after fix (D-13) | R03 |
| O-04 | Health | `/health` | Healthy | As expected | Pass | A: HealthEndpoint_ReportsHealthy |
| PF-01 | Polled panel with 1,000 tasks | Measure size and time | Small and fast | **172 KB, 41 ms before**; 6.6 KB, 30 ms after | Pass after fix (D-11) | R06, R07, PRODUCTION-READINESS.md §4 |
| PF-02 | All pages, sample data | 30 requests each | Under 100 ms | 5 to 11 ms medians | Pass | §4 |
| UX-01 | Accessibility | axe-core WCAG 2 A/AA on 11 pages | No problems | **6 problems before**; 0 after | Pass after fix (D-14) | Scan results in the Assignment 8 package |
| UX-02 | Version shown | Footer | "Version 1.0.0" | "Sprint 6 build" before | Pass after fix (D-16) | R08 |
| UX-03 | Observed usability test | A person who didn't build Atlas tries 3 tasks | Completes them without help | Not run yet | Waiting for Koda | Assignment 7 package |
| D-01..10 | Live smoke test | See DEPLOYMENT.md | All pass | All pass on the Sprint 6 build, 2026-12-04 | Pass; repeat on 1.0 | PRODUCTION-READINESS.md §7 |

The 41 security tests are listed one by one in [SECURITY.md](SECURITY.md).

## 3. Defect reports

Every significant defect found across the project. Priority: **High** = wrong data, a security hole or a blocked
workflow; **Medium** = a visible failure with a workaround; **Low** = cosmetic or only at scale.

| Bug ID | Problem | Steps to reproduce | Expected | Actual | Priority / status |
| --- | --- | --- | --- | --- | --- |
| D-01 | Unknown status moved a task to Not Assigned (Sprint 4) | Post `status=Banana` to ChangeStatus | Refused | Task silently became Not Assigned | High / fixed, verified by InvalidStatusValue_IsHandled |
| D-02 | Mobile menu button invisible (Sprint 4) | Open the site on a phone | ☰ button visible | Invisible | Medium / fixed, verified on the phone |
| D-03 | SQL Server refused the Notifications table (Sprint 5) | Apply the first migration | Tables created | "multiple cascade paths" error | High / fixed, verified by every database test |
| D-04 | Tests read stale data (Sprint 5) | Assert after an action with the same DbContext | Saved values | Cached values | Medium / fixed (fresh context per check) |
| D-05 | "Database unavailable" page needed the database (Sprint 5) | Stop the database, open a page | 503 page | Crash inside the error page | High / fixed, verified by DatabaseUnavailable_ShowsFriendlyPage |
| D-06 | Sign-up could take over a sample person (Sprint 6) | Sign up with marcus@brightside.example's email before he had an account | Refused | Linked to Marcus's data | High / fixed, verified by S12 |
| D-07 | Not-found page needed sign-in (Sprint 6) | Signed out, open a missing page | 404 | Sent to sign-in | Low / fixed |
| D-08 | Sign-in form inside the dashboard panel | Open the dashboard; let the sign-in expire; wait 15 s | Sent to the sign-in page | Sign-in page pasted into "My tasks" | Medium / fixed, verified by browser script (S7-01, S7-02) |
| D-09 | Expired form showed a blank page | Post a form with a stale anti-forgery token | Explanation | Empty 400 page | Medium / fixed, verified by R04 |
| D-10 | Too-large upload gave no reason | Upload over 30 MB in one go | Explain the limits | "Something went wrong" | Low / fixed, verified by R05 |
| D-11 | Polled panel re-sent the whole list | Large data, open the dashboard | Small panel | 172 KB every 15 s, 39,000 px tall | Medium / fixed, verified by R06, R07 and the timing run |
| D-12 | Pages loaded every person in the database | Large data, open any task page | The team's people | All 2,000 people | Low / fixed, verified by the timing run (task page 14 → 6.5 ms) |
| D-13 | SQL commands flooded the production log | Run in Production, read the log | Useful lines | 110 SQL lines at start; 13,305 for one run | Medium / fixed, verified by R03 and the 275-line rerun |
| D-14 | Accessibility failures | axe-core scan | No WCAG A/AA problems | 6 problems (calendar roles, contrast) | Medium / fixed, verified by the rescan (0) |
| D-15 | Every file listed as 0 B | Submit a file, look at the task | Real size | "0 B" | Low / fixed, verified by R12 and the rerun walkthrough |
| D-16 | Footer said "Sprint 6 build" | Open any page | Version | Development label | Low / fixed, verified by R08 |

Unresolved problems are not defects in the code but limits of 1.0; they are in [KNOWN-ISSUES.md](KNOWN-ISSUES.md).

## 4. Fix verification

For each Sprint 7 and 8 fix: the failing check was recorded first (screenshot, test failure or measurement), the fix was
made, the same check was repeated and passed, and the related behaviour was checked (the full suite, plus the
walkthrough for UI changes). Examples:

- **D-09:** R04 was written first and failed (empty body). After `[IgnoreAntiforgeryToken]` on the error pages it
  passed; the full suite then showed one new failure, `UnknownTask_ShowsFriendly404`, because the rewritten status page
  encoded an apostrophe. That was fixed and the suite passed again (a regression caught by regression testing).
- **D-08:** the browser script showed the sign-in form inside the panel on the old build and a redirect to
  `/Account/SignIn?ReturnUrl=%2F` on the new one; the bell and panel polling still work when signed in (walkthrough).
- **D-11 / D-12:** the timing run was repeated on the same data with the same script (table in
  PRODUCTION-READINESS.md §4). R07 checks the panel still lists only the person's own unfinished tasks in this team.
- **D-14:** the scan was re-run on all 11 pages: 0 problems, then 0 again after a second round for two items the first
  fix had not covered (an outline button and empty board columns).
- **D-15:** R12 and a fresh walkthrough on SQLite (the live engine) both show the real size.

## 5. Regression testing

| Change | Related functionality | Tests run | Result |
| --- | --- | --- | --- |
| Request log, start-up line, logging levels | Every request | Full suite | 96/96, then 107/107 with R01 to R11 |
| Dashboard panel and team-only people | Dashboard, task lists, task page, new-task form, board | Full suite, timing run, walkthrough | 107/107 after the one fix above |
| Error pages skip the anti-forgery check | 400/404/403/500 pages, all forms | Full suite (anti-forgery and 404 tests) | Pass |
| SMTP email | Sign-up, confirmation, reset | Full suite (S11, S14 still use the log sender) + R09 to R11 | Pass |
| Accessibility colours and calendar markup | Dashboard, task page, board, notifications | Walkthrough screenshots, scan | Pass |
| File size from the database | Task page file lists, downloads | R12, attachment and download tests, SQLite test | Pass |
| **Final run, Version 1.0.0** | Everything | `dotnet test`: 108 tests | **108 passed, 0 failed** |

## 6. Test summary

| Area | Tests | Passed | Failed | Notes |
| --- | --- | --- | --- | --- |
| Functional | 18 cases (34 automated tests incl. data) | 18 | 0 | |
| Validation / error handling | 11 cases | 11 | 0 | 2 passed only after fixes (D-09, D-10) |
| Security | 41 automated + 7 negative cases | 48 | 0 | Matrix in SECURITY.md |
| Persistence | 5 cases | 5 | 0 | D-15 fixed |
| Usability | Walkthrough (21 screens), accessibility scan (11 pages) | 2 | 0 | Observed test with a person still to run |
| Performance | 8 pages × 2 data sets | 16 | 0 | After D-11 and D-12 |
| Reliability | 12 scenarios (RT-01 to RT-12) | 12 | 0 | 3 passed only after fixes |
| Deployment | 13 smoke checks | 13 | 0 | Sprint 6 build; repeat after publishing 1.0 |
| Regression | Full suite after every change | 108 | 0 | Final run 2026-12-04 |

# Sprint 6: security and access control

## 6.1 Automated security tests

96 tests, all passing on 2026-11-09 (54 from Sprints 4 and 5, 42 new). The new ones are the security test matrix in
[SECURITY.md](SECURITY.md) §5: signed out and signed in, allowed and refused, each role's boundaries, and attempts to
reach another team's or another person's data by changing a number in the address, editing a cookie, or posting a form
directly. One more test starts the app the way the live site does, on SQLite. The Sprint 4 and 5 tests now sign in
through the real sign-in form instead of the old "Viewing as" switcher.

## 6.2 Manual access-control test (the brief's eight steps)

To do by hand on Koda's PC (Visual Studio, LocalDB) and on the live site, with screenshots for the submission:

| # | Step | Expected | PC | Live |
| --- | --- | --- | --- | --- |
| 1 | Signed out, open `/Tasks` | Sign-in page | | |
| 2 | Sign in with a wrong password | "That email and password don't match an account." | | |
| 3 | Sign in as Marcus (Team Member) | Marcus's dashboard | | |
| 4 | Open one of Marcus's tasks and post a comment | Comment saved (allowed) | | |
| 5 | As Marcus, type `/Tasks/Create` in the address bar | 403 "You don't have permission to do that" | | |
| 6 | As Marcus, open "Product photo retouching" and try to set it to Completed | "Only Team Leaders can mark tasks as Completed." | | |
| 7 | As Marcus, switch to Corner Bakery, note a task's number, switch back to Brightside, open `/Tasks/Details/<that number>` | "We couldn't find that page" (404) | | |
| 8 | Sign out, sign in as Sarah (Team Leader), approve the task | "Task approved and marked Completed." | | |
| 9 | Sign out, then press the browser's Back button and reload | Sign-in page again | | |
| 10 | PC only: create an account, open the developer mailbox, confirm the email, create a team | New team with only its own data | | |

# Sprint 5: persistent data

## 5.1 Automated tests against SQL Server

54 tests, all passing on 2026-10-25. Every test runs against a real SQL Server database: each test creates its own empty
database from the migrations, and drops it afterwards. Locally that's LocalDB; in GitHub Actions it's a SQL Server 2022
container. The 44 Sprint 4 tests all still pass on the database version, and 10 new tests (`DataTests.cs`) cover
persistence:

| Assignment test | Test | What it proves | Result |
| --- | --- | --- | --- |
| Create | `CreateTask_WithValidInput_AppearsOnBoard`, `CreateProject_IsSaved` | A new task and a new project are saved | Pass |
| Read | `Read_TaskDetailsShowSavedCommentAndFile` | A saved comment and file show on the task page, and the file downloads with the right contents | Pass |
| Update | `Update_EditTask_SavesNewValues` | New title, description, due date and assignees are saved; the old assignee is removed | Pass |
| Delete | `Delete_RemovesTaskWithItsCommentsAndFiles_KeepsNotifications` | The task, its comments and its files are gone; its notification stays without a link | Pass |
| Required field | `CreateTask_WithoutTitle_ShowsValidationMessage` | "Give the task a title." and nothing saved | Pass |
| Invalid input | `Update_TitleTooLong_IsRejectedAndNothingChanges`, `CreateTask_WithPastDueDate_IsRejected`, `CreateTask_WithGarbageDate_IsRejected`, `CreateProject_DuplicateName_ShowsValidationMessage` | Bad input is rejected with a message and the database is unchanged | Pass |
| Persistence after restart | `Persistence_TaskSurvivesAppRestart` | A task created through the app is still there, with the same details, after the app is stopped and a new one started on the same database; the sample data isn't added twice | Pass |
| Error handling | `Database_RejectsDuplicateEmail` | The database itself refuses a duplicate email (unique index) | Pass |
| Error handling | `RejectedSave_BecomesFriendlyMessage_OnThePageYouCameFrom` | A save the database rejects becomes a plain message on the previous page | Pass |
| Error handling | `DatabaseUnavailable_ShowsFriendlyPage_WithoutTechnicalDetails` | With no database, pages return 503 "Atlas can't reach its database right now", with no exception text; `/health` reports 503 | Pass |

## 5.2 Browser walkthrough and restart, local

On 2026-10-25 a Playwright script drove Chromium through the data lifecycle on a Release build in Production mode,
connected to SQL Server 2022, starting from an empty database. Screenshots are in [`screenshots/`](screenshots/):

| # | Step | Result | Screenshot |
| --- | --- | --- | --- |
| 1 | New task with no title | "Give the task a title." | `s5-01-validation-required.png` |
| 2 | New task due in the past | "The due date can't be in the past." | `s5-02-validation-past-date.png` |
| 3 | Fill in "Persistence check: client logo files", Website Refresh, Marcus | Form ready | `s5-03-create-form.png` |
| 4 | Create | "Created …" and the task page | `s5-04-created-details.png` |
| 5 | Edit the title and due date | "Task updated." with the new values | `s5-05-updated.png` |
| 6 | All team tasks before the restart | Task listed | `s5-06-before-restart.png` |
| 7 | Delete "Update team holiday calendar" | Confirmation page, then "Deleted …" | `s5-07-delete-confirm.png`, `s5-08-deleted.png` |
| 8 | **Stop the app** (process ended at 22:38:39 UTC), then start it again (22:38:46 UTC) | Started without re-adding sample data | (log) |
| 9 | All team tasks after the restart | Updated task still there; deleted task still gone | `s5-09-after-restart.png` |
| 10 | Open the task after the restart | Same title, description, project, due date and assignee | `s5-10-after-restart-details.png` |
| 11 | Start the app with an unreachable database | 503 "Atlas can't reach its database right now" | `s5-11-database-unavailable.png` |

The rows behind steps 4 to 9, queried in SQL Server after the restart:

| TaskId | Title | Status | DueDate | Project | Assigned to |
| --- | --- | --- | --- | --- | --- |
| 11 | Persistence check: client logo files (updated) | Assigned | 2026-11-07 | Website Refresh | Marcus Vance |

`SELECT COUNT(*) FROM Tasks WHERE Title = 'Update team holiday calendar'` returned 0, and `__EFMigrationsHistory`
holds `20261025222552_InitialCreate`.

## 5.3 Schema check

After the migration, SQL Server has the ten Atlas tables (ActivityEntries, Attachments, Comments, Notifications,
Projects, TaskAssignees, Tasks, TeamMembers, Teams, Users) plus `__EFMigrationsHistory`, and 17 foreign keys matching
[DATA-MODEL.md](DATA-MODEL.md). `dotnet ef migrations has-pending-model-changes` reports no differences between the
model and the migrations.

## 5.4 Koda's PC (Visual Studio and LocalDB)

Azure couldn't create a live database this sprint (DR-0009), so Koda repeated the restart test on their own PC on
2026-10-25 (evening, local time), running from Visual Studio against LocalDB:

| Step | Result |
| --- | --- |
| First F5 | EF Core created the AtlasTaskFlow database and ran the migration; sample teams added |
| Created "title of something" (Website Refresh, due Nov 1, Marcus Vance), then edited it to "title of something 2" | "Created …" and "Task updated." |
| Stopped the app at 10:17 PM, started it again at 10:18 PM | Started without re-adding sample data |
| All team tasks and the task page after the restart | "title of something 2" still there with the same project, due date and assignee |
| SQL Server Object Explorer | All ten tables in LocalDB; dbo.Tasks shows the row as TaskId 11 |

Koda's screenshots are in the Word submission.

# Sprint 4

Testing happened at three levels: automated unit and integration tests on every build, a scripted browser walkthrough
locally, and a smoke test against the live Azure site after each deployment.

## 1. Automated tests (`dotnet test`)

44 tests, all passing locally on 2026-10-25. They also run in GitHub Actions on every push and pull request; the results
are uploaded as the `test-results` artifact.

**Unit tests** (`TaskWorkflowServiceTests`, 20 tests) check each rule in isolation:

| Area | What's checked |
| --- | --- |
| Projects | New teams get a default "Tasks" project |
| Creating tasks | No assignees means Not Assigned; several assignees all get notified; members can't create; people outside the team are ignored |
| Completion gate | Members get "Only Team Leaders can mark tasks as Completed."; leaders and delegated managers can approve; the completion time is recorded |
| Permissions | Members can't update tasks that aren't theirs; tasks from another team can't be changed or deleted |
| Pool | Picking up assigns the task to you; a task someone already has can't be picked up |
| Submitting work | Files are saved and the task moves to Needs Review with the leader notified; no files, or a file over 5 MB, is rejected |
| Review | Request changes sends the task back to In Progress with the feedback as a comment; empty feedback is rejected |
| Editing | Removing every assignee returns the task to Not Assigned |
| Discussion | Empty comments are rejected |

**Integration tests** (`AppIntegrationTests`, 24 tests) start the real app in memory and use it over HTTP like a browser:

| Assignment test type | Test | Result |
| --- | --- | --- |
| Core navigation | Dashboard, every task tab, new task, projects, new project, team and notifications pages load (10 cases) | Pass |
| Core navigation | The dashboard shows the review queue, my tasks, projects and recent activity | Pass |
| Primary workflow | Leader creates a task and it is saved as Assigned | Pass |
| Primary workflow | Member submits files and the task moves to Needs Review with the file attached | Pass |
| Primary workflow | Leader approves a task in review | Pass |
| Primary workflow | Member trying to complete a task sees the leader-only message and the status doesn't change | Pass |
| Validation | Missing title shows "Give the task a title." and nothing is saved | Pass |
| Validation | A due date in the past is rejected | Pass |
| Unexpected input | A due date that isn't a date is rejected | Pass |
| Unexpected input | An unknown status value is rejected (this test found a real bug, see the dev log) | Pass |
| Unexpected input | A form posted without its anti-forgery token is refused (400) | Pass |
| Error handling | A task that doesn't exist shows the friendly 404 page | Pass |
| Data isolation | After switching teams, the other team's tasks are hidden and can't be opened by URL | Pass |
| Live updates | The notification count endpoint returns the unread count | Pass |
| Deployment | `/health` returns Healthy | Pass |

## 2. Local browser walkthrough

A Playwright script drove Chromium through the main journey on a local Release build running in Production mode.
Every step completed. Screenshots are in [`screenshots/`](screenshots/):

| # | Step | Screenshot |
| --- | --- | --- |
| 1 | Leader dashboard loads | `01-dashboard-leader.png` |
| 2 | Projects list | `02-projects.png` |
| 3 | Project status board with all five columns | `03-board.png` |
| 4 | Task waiting for review, with approve / request changes | `04-review-task.png` |
| 5 | Empty title shows a validation message | `05-validation.png` |
| 6 | Task created and assigned to Marcus | `06-created.png` |
| 7 | Switched to Marcus: new task on his dashboard, bell shows a notification | `07-dashboard-member.png` |
| 8 | Marcus starts work, uploads a file and submits: Needs Review | `08-submitted.png` |
| 9 | Marcus tries to mark it Completed and is blocked | `09-blocked.png` |
| 10 | Marcus switches to his other team | `10-team-switch.png` |
| 11 | Sarah sees the review notification | `11-notifications.png` |
| 12 | Sarah approves: Completed | `12-approved.png` |
| 13 | Unknown task shows the 404 page | `13-not-found.png` |
| 14 | Dashboard on a phone-sized screen (390 px) | `14-mobile-dashboard.png` |

The page had no JavaScript errors; the only console message was the expected 404 from step 13.

## 3. Post-deployment smoke test

The deploy job checks the live site automatically after every deployment:

| Check | Expected |
| --- | --- |
| `/health` | 200, "Healthy" |
| `/` (dashboard) | 200, page contains "Atlas TaskFlow" |
| `/Tasks` | 200 |
| `/Projects` | 200, shows "Spring Campaign Launch" |
| `/Team` | 200, shows "Brightside Marketing" |
| `/Tasks/Details/999999` | 404 |

**First deployment, 2026-10-25** ([workflow run](https://github.com/kodasimmons59-prog/atlas-taskflow/actions/runs/40232502012), commit `d1ba462`), against <https://atlas-taskflow-koda-d8gjabatgvatgtcj.northcentralus-01.azurewebsites.net>:

| Check | Result |
| --- | --- |
| `/health` | 200 Healthy |
| `/` | 200 |
| `/Tasks` | 200 |
| `/Projects` | 200 |
| `/Team` | 200 |
| `/Tasks/Details/999999` | 404 as expected |

**Manual checks on the live site** (fill these in yourself in a browser):

| Check | Result | Date |
| --- | --- | --- |
| Live URL loads over HTTPS |Pass |10/25/26 |
| Create a task as Sarah and assign it to Marcus |Pass |10/25/26 |
| As Marcus: start, upload a file, submit for review |Pass |10/25/26 |
| As Marcus: try to mark Completed and see the block message |Pass |10/25/26 |
| As Sarah: open the notification and approve |Pass |10/25/26 |
| Switch Marcus to Corner Bakery Co. and confirm only its tasks show |Pass |10/25/26 |
| Open the site on a phone |Fail |10/25/26 |
