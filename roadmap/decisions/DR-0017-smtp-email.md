# DR-0017 Send account emails through any SMTP server, when one is configured

Date: 2026-12-04 · Status: accepted · Plan: PLAN-004

**Context:** Sprint 6 wrote account emails to the log until Atlas had an email service
([DR-0013](DR-0013-email-to-log.md)), and moved real email to Sprint 7. On the live site this means a person who signs
up can't confirm their email, so they can't create or join a team. Sending email needs an account with a mail
provider, which only Koda can create.

**Decision:** `SmtpEmailSender` sends the emails through an SMTP server when `Email:Smtp:Host` is set, using
`Email:Smtp:Port`, `Email:Smtp:EnableSsl`, `Email:Smtp:UserName`, `Email:Smtp:Password` and `Email:From`. On Azure these
are App Service settings; none are in the repo. Without a host, `LogEmailSender` is used exactly as before. If the mail
server can't be reached, the error is logged and the person's sign-up or reset still completes; they can ask for the
email again. SMTP was chosen over a provider's own SDK because every provider (Gmail, Outlook, SendGrid, Brevo, Azure
Communication Services) offers it, so no new package or lock-in is needed.

**Consequences:** real email is one configuration step away and is tested against a fake SMTP server (tests R09 and
R10). Until Koda adds the settings, the live site keeps the Version 1.0 known issue KI-01.
