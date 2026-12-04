# Atlas TaskFlow documentation

Version 1.0. Start with the document for what you need:

| You want to... | Read | Audience |
| --- | --- | --- |
| Know what Atlas is and try it | [../README.md](../README.md) | Everyone |
| Use Atlas | [USER-GUIDE.md](USER-GUIDE.md) | Team leaders and members |
| Understand and change the code, run it locally | [DEVELOPER-GUIDE.md](DEVELOPER-GUIDE.md) | Developers |
| See how the parts fit together | [ARCHITECTURE.md](ARCHITECTURE.md) | Developers, reviewers |
| Deploy and operate it on Azure | [DEPLOYMENT.md](DEPLOYMENT.md) | Whoever runs the live site |
| Fix something that went wrong | [TROUBLESHOOTING.md](TROUBLESHOOTING.md) | Users, developers, operators |
| Know the limits of 1.0 | [KNOWN-ISSUES.md](KNOWN-ISSUES.md) | Everyone |
| See what changed in 1.0 | [RELEASE-NOTES.md](RELEASE-NOTES.md) | Stakeholders |
| Security design and test matrix | [SECURITY.md](SECURITY.md) | Developers, reviewers |
| Tables and relationships | [DATA-MODEL.md](DATA-MODEL.md) | Developers |
| Test strategy, cases, defects and results | [TESTING.md](TESTING.md) | Developers, reviewers |
| Readiness evidence (Sprint 7) | [PRODUCTION-READINESS.md](PRODUCTION-READINESS.md) | Reviewers |
| Problems hit while building and how they were solved | [DEV-LOG.md](DEV-LOG.md) | Developers |
| What's planned and decided | [../roadmap/ROADMAP.md](../roadmap/ROADMAP.md) | Everyone |

Terms used everywhere: **team** (a business's workspace), **Team Leader**, **manager** (a member a leader has given
manager permissions), **Team Member**, **task**, **project**, the five statuses **Not Assigned, Assigned, In Progress,
Needs Review, Completed**, the **Not Assigned pool**, **review queue**, **submit files**, **approve**, **request changes**.

## Keeping the documentation current

Documentation is part of the product: a change isn't finished until its documents are.

| When this changes... | ...update these, in the same commit |
| --- | --- |
| A page, button, message or workflow | USER-GUIDE.md (and its screenshot), TESTING.md if a test changes |
| A controller, service, model or package | DEVELOPER-GUIDE.md, ARCHITECTURE.md if a component or dependency is new |
| A table or column (a migration) | DATA-MODEL.md, both migrations (SQL Server and SQLite) |
| A permission or sign-in rule | SECURITY.md and its test matrix |
| A setting, an Azure resource or the deploy steps | DEPLOYMENT.md, the configuration table in PRODUCTION-READINESS.md §6 |
| A bug is found | DEV-LOG.md if it taught something, TESTING.md's defect list; KNOWN-ISSUES.md if it isn't fixed |
| A release | RELEASE-NOTES.md, CHANGELOG.md, the version in `AtlasTaskFlow.csproj` |
| A significant technical choice | a new decision record in `roadmap/decisions/` |

After every deployment, re-check: the live URL and sample-account notes in README.md and DEPLOYMENT.md, the smoke-test
table, and that nothing in TROUBLESHOOTING.md describes behaviour that has changed. Delete instructions for things that
no longer exist rather than leaving them with a note. Never put a password, connection string or SMTP credential in any
document; name the setting instead.
