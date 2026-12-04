"""Adds a large, made-up data set to a copy of an Atlas SQLite database, for the Sprint 7 performance check.

Usage: python3 seed_load_data.py <atlas.db>

Run it after the app has created the database once (so the tables and the sample teams exist). It adds:
- 2,000 extra people in 100 extra teams, each team with 3 projects and 200 tasks (20,000 tasks), and
- 1,000 extra tasks in Brightside Marketing (team 1), a third of them assigned to Sarah or Marcus,
  plus 500 notifications for Sarah.
This is far more than a small business team would have, which is the point: it shows which pages slow down
as data grows, and whether a change helps.
"""
import random
import sqlite3
import sys
from datetime import datetime, timedelta, timezone

random.seed(7)
db = sqlite3.connect(sys.argv[1])
cur = db.cursor()
now = datetime.now(timezone.utc).replace(tzinfo=None)
ts = lambda d: d.strftime("%Y-%m-%d %H:%M:%S.%f")
day = lambda d: d.strftime("%Y-%m-%d 00:00:00")
statuses = ["NotAssigned", "Assigned", "InProgress", "NeedsReview", "Completed"]


def add_tasks(project_ids, count, creator, assignee_pool, prefix):
    for i in range(count):
        status = random.choice(statuses)
        due = now + timedelta(days=random.randint(-20, 60))
        cur.execute(
            'INSERT INTO Tasks (ProjectId, Title, Description, Status, DueDate, CreatedByUserId, CreatedAt, CompletedAt)'
            ' VALUES (?,?,?,?,?,?,?,?)',
            (random.choice(project_ids), f"{prefix} task {i + 1}", "Load-test task.", status, day(due), creator,
             ts(now), ts(now) if status == "Completed" else None))
        task_id = cur.lastrowid
        if status != "NotAssigned":
            for uid in random.sample(assignee_pool, k=min(len(assignee_pool), random.randint(1, 2))):
                cur.execute('INSERT INTO TaskAssignees (TaskId, UserId, AssignedAt) VALUES (?,?,?)', (task_id, uid, ts(now)))


# 100 other teams with 20 people each.
for t in range(100):
    users = []
    for u in range(20):
        cur.execute('INSERT INTO Users (FullName, Email, CreatedAt) VALUES (?,?,?)',
                    (f"Load User {t}-{u}", f"load{t}-{u}@load.example", ts(now)))
        users.append(cur.lastrowid)
    cur.execute('INSERT INTO Teams (TeamName, CreatedByUserId, CreatedAt) VALUES (?,?,?)', (f"Load Team {t}", users[0], ts(now)))
    team_id = cur.lastrowid
    for i, uid in enumerate(users):
        cur.execute('INSERT INTO TeamMembers (TeamId, UserId, Role, HasManagerPermissions) VALUES (?,?,?,0)',
                    (team_id, uid, "Leader" if i == 0 else "Member"))
    projects = []
    for p in range(3):
        cur.execute('INSERT INTO Projects (TeamId, ProjectName, Description, IsDefaultTasksProject) VALUES (?,?,?,?)',
                    (team_id, "Tasks" if p == 0 else f"Project {p}", None, 1 if p == 0 else 0))
        projects.append(cur.lastrowid)
    add_tasks(projects, 200, users[0], users, f"Team {t}")

# 1,000 more tasks for Brightside Marketing (team 1): Sarah (1), Marcus (2), Priya (3).
brightside_projects = [r[0] for r in cur.execute('SELECT ProjectId FROM Projects WHERE TeamId = 1')]
add_tasks(brightside_projects, 1000, 1, [1, 2, 3], "Brightside")
for i in range(500):
    cur.execute('INSERT INTO Notifications (UserId, TeamId, TaskId, Message, IsRead, CreatedAt) VALUES (1,1,NULL,?,?,?)',
                (f"Load notification {i}", 1 if i > 20 else 0, ts(now - timedelta(minutes=i))))
db.commit()
for table in ["Users", "Teams", "Projects", "Tasks", "TaskAssignees", "Notifications"]:
    print(table, cur.execute(f'SELECT COUNT(*) FROM "{table}"').fetchone()[0])
