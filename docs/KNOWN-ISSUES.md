# Known issues and limitations, Version 1.0

What Atlas TaskFlow 1.0 can't do yet, or does imperfectly. None of these stops a team from using the core workflow
(create, assign, work, submit, review, approve), which is why the release recommendation is **GO WITH KNOWN ISSUES**
([RELEASE-NOTES.md](RELEASE-NOTES.md)). Severity: **High** would block release, **Medium** affects some people in a
noticeable way, **Low** is an inconvenience or a limit of scale.

| ID | Issue | Who is affected and impact | Workaround | Severity | Plan |
| --- | --- | --- | --- | --- | --- |
| KI-01 | **No real email on the live site yet.** Confirmation and password-reset emails are only noted in the log until SMTP settings are added ([DR-0017](../roadmap/decisions/DR-0017-smtp-email.md)). | Someone new who signs up on the live site can't confirm their email, so they can't create or join a team. People who forget their password can't reset it. | Use the sample accounts, or add the `Email__Smtp__*` settings in Azure ([DEPLOYMENT.md](DEPLOYMENT.md) step 6). On a PC, `/dev/mailbox` shows the emails. | Medium | Fixed by configuration; the code is ready and tested |
| KI-02 | **The Free plan sleeps.** Azure's F1 plan stops the app after about 20 minutes without visitors. | The first visit after a quiet spell can take 20 to 60 seconds. | Refresh. Open the site a minute before a demo. A paid plan with **Always On** removes it. | Low | Version 2.0 hosting choice |
| KI-03 | **One SQLite file, no automatic backups.** The live data is a single file on the App Service disk ([DR-0010](../roadmap/decisions/DR-0010-sqlite-on-live-site.md)). | If the file were damaged or the App Service deleted, the data would be lost. The app must run as one instance. | Download `/home/data/atlas-taskflow.db` through the Kudu console now and then ([TROUBLESHOOTING.md](TROUBLESHOOTING.md)). | Medium | Azure SQL with point-in-time restore when the subscription allows it |
| KI-04 | **Lists aren't split into pages.** | With 1,000 tasks in one team, "All tasks" is a 600 KB page (about 60 ms on a PC). A small business team is far below that. | Use the filters (mine, Not Assigned, review). | Low | Paging and search in Version 2.0 |
| KI-05 | **An open dashboard keeps the sign-in alive.** The 15-second refresh counts as activity, so the 8-hour sign-in doesn't run out while a dashboard tab is open and visible. | Someone who leaves Atlas open on a shared computer stays signed in. | Sign out on shared computers. | Low | Stop polls from renewing the sign-in, or move to SignalR |
| KI-06 | **The sample accounts share one demo password**, kept in an App Service setting ([DR-0015](../roadmap/decisions/DR-0015-demo-accounts.md)). | Anyone who knows it can sign in as Sarah, Marcus, Priya or Leo and see or change the made-up sample data. | None needed for the course; the data is fictional. | Low | Remove the setting and the sample accounts before real customers use Atlas |
| KI-07 | **No way to remove someone from a team or delete an account.** | A team leader can't take away access from someone who left. | None in the app. | Medium | Version 2.0 |
| KI-08 | **No two-step sign-in.** | Accounts rely on the password alone (with lockout after 5 wrong tries). | Use a strong password. | Low | Version 2.0 (Koda's Sprint 6 reflection) |
| KI-09 | **Due dates use the server's date.** The live server runs on UTC, so a task due today counts as overdue from 6 PM US Central time (7 PM during daylight saving). | The "Overdue" count can go up a few hours early in the evening. | None needed; the due date itself is shown correctly. | Low | Store each team's time zone |
| KI-10 | **Files are stored in the database, 5 MB each, 5 per upload** ([DR-0007](../roadmap/decisions/DR-0007-files-in-database.md)). | Larger files can't be attached; many files make the database file large. | Share large files by link in the discussion. | Low | Azure Blob Storage |
| KI-11 | **Notifications and activity lines are never cleaned up.** | Over years the lists grow; the bell count is unaffected. | "Mark all as read". | Low | Archive after 90 days |
| KI-12 | **The one-submit-per-form guard is in the browser only.** | A script or a browser with JavaScript off could still send a form twice. | None needed for people using the app normally. | Low | Server-side duplicate check if it is ever seen in the log |

Fixed before release (no longer known issues): see the [development log](DEV-LOG.md) §10 to §15 and the defect list in
[TESTING.md](TESTING.md).
