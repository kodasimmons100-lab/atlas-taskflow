# DR-0016 Log one line per request and keep SQL out of the normal log

Date: 2026-12-04 · Status: accepted · Plan: PLAN-004

**Context:** Sprint 7 asks whether we would know that Atlas failed and could investigate it. The live site's only
log is the App Service log stream (the console). The log had every SQL command in it (13,305 lines for one short
performance run), no line per request, no time stamps and nothing that tied a user's error page to a log entry
([dev log](../../docs/DEV-LOG.md) §13).

**Decision:** a small middleware writes one line per request: method, path, status, time taken and the Atlas user id.
Requests slower than `Atlas:SlowRequestMs` (1,000 ms) and server errors are warnings. Lines have a UTC time stamp and
the request's ids, including the trace id that the error page shows as "Request ID". Query strings, form fields and
cookies are never logged, because they can hold personal data or one-time tokens. EF Core's SQL commands log at
Warning. At start-up one line gives the version, environment, database engine, email mode and whether sample accounts
are on, without any secret values. `/health` stays as it was (Healthy/Unhealthy, checks the database).

**Alternatives:** Application Insights gives searchable logs, request charts and alerts, but needs an extra Azure
resource and its connection string, and the course brief says advanced monitoring isn't expected. It is the first
step for Version 2.0. ASP.NET Core's built-in HTTP logging was also possible, but logs headers and is far noisier.

**Consequences:** the log stream shows what people did and how long it took, and a user's Request ID can be found.
Nothing alerts anyone yet; someone has to look. Turning on **App Service logs** in the portal is needed to keep the log
on Azure (see [DEPLOYMENT.md](../../docs/DEPLOYMENT.md)).
