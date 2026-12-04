# PLAN-004 Production readiness

Status: `REVIEW` · Sprint 7 · Source: Assignment 7 brief ([OV-010](../rulings/OV-010-complete-assignments-7-to-13.md))

## Goal

Find out whether Atlas is ready for real users, with evidence: reliability, observability, performance, usability,
configuration, deployment, known issues, and a readiness recommendation. Fix what the evidence says needs fixing.

## Scope

In: the readiness checklist; reliability tests (session expiry, expired forms, repeated submissions, oversized
uploads, database errors, restarts); request logging and quieter logs; a performance check with sample and large
data, with fixes; a usability walkthrough and an observed usability test; configuration review; real email when SMTP
settings exist (carried over from PLAN-003); a deployment check of the live site; known issues; the Word package.

Out (carried over, decided): Azure SQL (Azure for Students still can't create it, DR-0010 stays); Application Insights
and alerts (DR-0016 explains); retiring the demo password, which the instructor needs until grading is done (DR-0015).

## Steps

| Step | State |
| --- | --- |
| Readiness checklist and evidence ([PRODUCTION-READINESS.md](../../docs/PRODUCTION-READINESS.md)) | Done |
| Reliability fixes: expired sign-in while polling, blank expired-form page, upload-too-large message, one submit per form ([dev log](../../docs/DEV-LOG.md) §10, §11) | Done |
| Observability: request log, start-up line, SQL out of the log ([DR-0016](../decisions/DR-0016-request-logging.md)) | Done |
| Performance check with a 21,000-task data set and fixes (`tests/perf/`, dev log §12) | Done |
| Real email through SMTP when configured ([DR-0017](../decisions/DR-0017-smtp-email.md)) | Done in code; Koda decides whether to configure it |
| Tests R01 to R12 (108 tests in total, all passing) | Done |
| Usability test with a person who didn't build Atlas | Waiting for Koda |
| Live deployment check of the new version | Waiting for Koda to publish |
| Word package; reflection in Koda's words | Drafted; reflection waiting for Koda |

## Done when

The package is complete with Koda's usability observations and reflection, the new version is live and checked, and
Koda accepts it.
