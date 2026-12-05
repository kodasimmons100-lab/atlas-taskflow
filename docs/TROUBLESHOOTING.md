# Troubleshooting Atlas TaskFlow

Common problems, what usually causes them, how to fix them and how to check the fix worked. For where the logs are,
see §"Finding information" at the end.

| Problem | Possible cause | Resolution | Verification |
| --- | --- | --- | --- |
| The live site takes 20 to 60 seconds to open | The Free plan put the app to sleep after ~20 minutes idle (KI-02) | Wait and refresh; before a demo open `/health` a minute early | `/health` answers `Healthy` in under a second |
| "That email and password don't match an account" on the live site for the sample people | `DemoAccounts__Password` wasn't set when the app started, or it doesn't meet the password rules | Set it in Azure (DEPLOYMENT.md step 4), then **Restart** the web app | Start-up log line says `Sample accounts: on`; sign-in works |
| "This account is locked" | 5 wrong passwords in a row | Wait 15 minutes, or reset the password | Sign-in works |
| A new user never gets the confirmation email (live site) | No SMTP settings: emails only go to the log (KI-01) | Add the `Email__Smtp__*` settings (DEPLOYMENT.md step 6), or use a sample account | Start-up line says `Email: SMTP`; log shows `Sent email "Confirm your Atlas TaskFlow email"` |
| Email is configured but nothing arrives | Wrong host, port, user name or password; the provider needs an app password; or it went to spam | Read the log line `Couldn't send email ... through <host>` and its error; check the settings; check spam | Ask for a new link on My teams; it arrives |
| **403** "You don't have permission to do that" | The action is for leaders or managers | Ask the Team Leader, or ask to be made a manager | The leader's view shows the action |
| **404** for a task that exists | It belongs to a different team than the one you're viewing | Switch team with the **Team** badge | The task opens |
| **400** "That form had expired" | The page was open a long time, or you signed in again in another tab | Go back, reload the page, send again | The action succeeds |
| **413** "Those files are too large" | A file over 5 MB, or more than 5 files | Choose smaller or fewer files; share big files by link | Upload succeeds |
| **503** "Atlas can't reach its database right now" | Live: the `/home` disk is briefly unavailable or the database file is locked; PC: LocalDB isn't running | Live: wait, then **Restart** the web app. PC: run `sqllocaldb start MSSQLLocalDB` | `/health` says `Healthy` |
| "Something went wrong on our side" with a Request ID | An unexpected error | Find the Request ID's middle part (the TraceId) in the log stream and read the error under it | The same action works after the fix |
| The dashboard sends you to the sign-in page by itself | Your sign-in expired (8 hours), or you signed out in another tab | Sign in again; you return to the dashboard | Dashboard shows |
| Sarah's old tasks are gone after a deployment (live) | The SQLite file isn't under `/home/data` (custom connection string) or the App Service was recreated | Remove any `DefaultConnection` setting on the live site; restore the database file from your copy (below) | Data is back after a restart |
| Visual Studio: "LocalDB is not supported on this platform" or cannot connect | LocalDB isn't installed or not started | Install the ASP.NET and web development workload; `sqllocaldb start MSSQLLocalDB` | App starts, sign-in page appears |
| Visual Studio publish fails | Signed into the wrong account, or the App Service was stopped | Sign in with the school account; start the app in the portal; try **Publish** again | The live footer shows the new version |
| Tests fail with "Cannot open database" | No SQL Server for the tests | Run them on Windows with LocalDB, or set `ATLAS_TEST_SQLSERVER` | `dotnet test` passes |
| `roadmap-lint.py` fails | A plan's status doesn't match the roadmap register, or a link is broken | Fix the file it names | `roadmap ok` |

## Finding information

- **Live log:** Azure portal > **atlas-taskflow-koda** > **Monitoring > App Service logs**: turn on **Application
  logging (Filesystem)**, save. Then **Monitoring > Log stream** shows lines as they happen. Each request is one line:
  `GET /Tasks responded 200 in 14 ms (user 2)`.
- **Older log files:** **Development Tools > Advanced Tools (Kudu) > Go**, then **Debug console > Bash** and open
  `/home/LogFiles`.
- **Is it running?** `https://<site>/health` says `Healthy` when the app and its database answer.
- **Which version is live?** The footer of every page, and the log's start-up line.
- **Back up the live data:** in the Kudu console go to `/home/data` and download `atlas-taskflow.db` (do it when nobody
  is using the site). To restore, stop the app, upload the file in its place, start the app.
- **On a PC:** Visual Studio's **Output** window (Show output from: AtlasTaskFlow) shows the same log.
