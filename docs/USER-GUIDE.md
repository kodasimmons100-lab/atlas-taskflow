# Atlas TaskFlow user guide

Version 1.0. Atlas TaskFlow helps a small business team keep track of who is doing what, by when, and what is waiting
for the leader's review. This guide is for team leaders and team members. Pictures are in
[screenshots/v1](screenshots/v1).

## Getting started

### Open Atlas and sign in

Go to <https://atlas-taskflow-koda-d8gjabatgvatgtcj.northcentralus-01.azurewebsites.net>. If nobody has used it for a
while, the first page can take up to a minute to appear; that's the hosting plan waking up.

Sign in with your email and password (picture U01). After 5 wrong passwords the account is locked for 15 minutes.
**Forgot your password?** sends you a link to choose a new one.

> To try Atlas, use the sample accounts: `sarah@brightside.example` (Team Leader) or `marcus@brightside.example`
> (Team Member). The password is given with the course submission.

### Create an account

Click **Create account** (U02) and enter your name, email and a password with at least 8 characters, an upper case
letter, a lower case letter and a number. Atlas then asks you to confirm your email: open the link in the email it
sends you. You need a confirmed email before you can create or join a team.

### Create a team, or join one

On **My teams**: type a team name and click **Create team** to start your own (you become its Team Leader), or accept an
invitation a leader sent to your email address. You can belong to several teams.

## The main screen

![Dashboard](screenshots/v1/U03-leader-dashboard.png)

- **Top bar:** Dashboard, Tasks, Projects, Team; the **Team** badge shows which team you're working in (click it to
  switch); the **bell** shows unread notifications; your name opens a menu with your role and **Sign out**.
- **Counts:** your open tasks, tasks waiting for review (leaders), the Not Assigned pool, and overdue tasks. Click one to
  see the list.
- **Review queue** (leaders): work members have submitted.
- **My tasks:** your unfinished tasks, soonest due first (the 10 nearest; **See all my tasks** shows the rest). It
  updates by itself every 15 seconds ("Live").
- **Projects:** progress bars. **Calendar:** due dates for the month (leaders see the whole team's).
  **Recent activity:** what happened lately.

## What each role can do

| | Team Member | Manager (a member the leader trusts) | Team Leader |
| --- | --- | --- | --- |
| See the team's tasks, projects and people | ✓ | ✓ | ✓ |
| Pick up a task from the Not Assigned pool | ✓ | ✓ | ✓ |
| Start work and submit files on tasks assigned to you | ✓ | ✓ | ✓ |
| Comment on tasks | ✓ | ✓ | ✓ |
| Create, edit, delete and assign tasks; create projects | | ✓ | ✓ |
| Approve a task (Completed) or send it back | | ✓ | ✓ |
| Invite people, give or take manager permissions | | | ✓ |

## Task statuses

**Not Assigned** (in the pool) → **Assigned** → **In Progress** → **Needs Review** → **Completed**. Only leaders and
managers can mark a task Completed. If a leader sends a task back, it returns to In Progress with their feedback in the
discussion.

## Leaders: create and assign a task

1. Click **+ New task** on the dashboard (or on a project).
2. Fill in the **Title** (required), a description, the **Project** (new tasks go in "Tasks" unless you pick another),
   the **Due date** (it can't be in the past) and tick who it's **assigned to**. Tick nobody to put it in the Not
   Assigned pool. (U04)
3. Click **Create task**. The task page opens with "Created ..." at the top (U05), and the people you assigned get a
   notification.

If something is missing or wrong, the form says what next to the field and nothing is saved (U06). To change a task
later, open it and click **Edit**; **Delete** asks you to confirm first. You can attach **reference files** (examples,
briefs) on the task page.

## Members: find, do and submit your work

1. The bell shows a new notification (U07). Click it, or open the task from **My tasks** (U08).
2. Click **Start working**. The task moves to In Progress.
3. When you're done, under **Submit your work**, choose up to 5 files (5 MB each), add a note if you like and click
   **Submit files** (U09). The task moves to **Needs Review** and your leader is notified (U10).
4. If you try to mark it Completed yourself, Atlas tells you "Only Team Leaders can mark tasks as Completed." (U11).

Want more work? **Tasks > Not assigned** lists the pool (U18). Open a task and click **Pick up this task**.

## Leaders: review submitted work

1. Submitted work appears in the **Review queue** on your dashboard and in the bell (U13).
2. Open the task, download the submitted files, and either click **Approve and complete** (U14) or **Request changes**,
   write what needs changing and click **Send back to In Progress**. Feedback is required, so a task is never sent back
   without an explanation.

## Projects and the board

**Projects** lists the team's projects with progress (U15). Open one for its board: a column for each status (U16).
Leaders and managers can create projects.

## Your team

The **Team** page (U17) lists members and roles. Leaders can type an email address under **Invite someone** and click
**Send invitation**; the person accepts it on **My teams** after signing in with that address. Leaders can click **Make
manager** to let a member create and approve tasks.

## Several teams

If you belong to more than one team, click the **Team** badge and choose another team (U12). Everything you see
switches to that team; you never see two teams' work mixed together.

## Discussion and notifications

Each task has a **Discussion** at the bottom: write a message and click **Post**. The bell counts unread
notifications (assignments, submissions, approvals, requests for changes); the Notifications page lists them, and
**Mark all as read** clears the count.

## Messages you might see

| Message | What it means |
| --- | --- |
| "That email and password don't match an account." | Check both and try again. After 5 tries the account is locked for 15 minutes. |
| On My teams: "...confirm your email, then create a team or accept an invitation" | Open the link in the confirmation email (or ask for a new one on My teams). |
| **403** "You don't have permission to do that" | That action is for leaders or managers (U20). |
| **404** "We couldn't find that page" | It was deleted, or it belongs to another team than the one you're viewing (U19). Switch team and try again. |
| **400** "That form had expired" | The page was open too long or you signed in again elsewhere. Go back, reload, send again. |
| **413** "Those files are too large" | Each file can be up to 5 MB, 5 files at a time. |
| **503** "Atlas can't reach its database right now" | Nothing was lost. Wait a minute and try again. |
| "Something went wrong on our side" with a Request ID | Try again; if it keeps happening, send the Request ID to whoever runs Atlas. |

## Signing out

Click your name at the top right, then **Sign out**. Sign out on shared computers: an open dashboard keeps you signed
in (KI-05). Atlas works on a phone too (U21); the menu is under the ☰ button.
