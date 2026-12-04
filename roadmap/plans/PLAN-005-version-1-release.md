# PLAN-005 Version 1.0 release

Status: `ACTIVE` · Sprint 8 · Source: Assignment 8 brief ([OV-010](../rulings/OV-010-complete-assignments-7-to-13.md))

## Goal

Release Atlas TaskFlow 1.0: final and regression testing, fixing important defects, polish, security and data checks,
the live deployment and its smoke test, finished documentation, release notes, known issues, and a GO/NO-GO decision.

## Scope

In: the approved Version 1.0 scope from Sprints 3 to 7, nothing new. Accessibility fixes from an automated scan, removal
of development leftovers, version 1.0.0 in the app, the documentation set in [docs/](../../docs/README.md), release notes
and the Word package.

Out: new features (the brief says not to add them because time remains). Version 2.0 ideas go in the release notes.

## Steps

| Step | State |
| --- | --- |
| Final test plan and regression run ([TESTING.md](../../docs/TESTING.md)) | Done: 108 automated tests pass |
| Defects found and fixed (dev log §14, §15) | Done |
| Polish: version 1.0.0 footer, accessibility scan clean on 11 pages | Done |
| Documentation set: user guide, developer guide, architecture, deployment, troubleshooting, known issues, release notes | Done |
| GO/NO-GO recommendation | Drafted: GO WITH KNOWN ISSUES; Koda decides |
| Publish 1.0 to Azure from Visual Studio, smoke test, release date | Waiting for Koda |
| Merge to `main` and tag `v1.0.0` | Waiting for Koda |
| Word package; reflection in Koda's words | Drafted; reflection waiting for Koda |

## Done when

1.0 is live and smoke-tested, Koda has made the release decision, the package has Koda's reflection, and Koda accepts it.
