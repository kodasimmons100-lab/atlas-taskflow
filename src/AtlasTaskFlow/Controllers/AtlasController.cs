using AtlasTaskFlow.Models;
using AtlasTaskFlow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AtlasTaskFlow.Controllers;

/// <summary>
/// Shared plumbing for the pages that show a team's data: the current user/team and flash messages.
/// Every one of these pages needs a signed-in user (the fallback policy in Program.cs) who belongs to a team; someone
/// without a team yet is sent to the Workspace page to create or join one.
/// </summary>
public abstract class AtlasController : Controller
{
    protected AtlasController(AtlasStore store, CurrentUserContext current)
    {
        Store = store;
        Current = current;
    }

    protected AtlasStore Store { get; }
    protected CurrentUserContext Current { get; }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!Current.HasTeam)
            context.Result = RedirectToAction("Index", "Workspace");
    }

    protected void FlashSuccess(string message) => TempData["Success"] = message;
    protected void FlashError(string message) => TempData["Error"] = message;

    private Dictionary<int, User>? _teamUsers;
    private Dictionary<int, Project>? _teamProjects;

    /// <summary>The current team's people by id, loaded once per request.</summary>
    protected IReadOnlyDictionary<int, User> TeamUsers =>
        _teamUsers ??= Store.GetTeamUsers(Current.Team.TeamId).ToDictionary(u => u.UserId);

    /// <summary>The current team's projects by id, loaded once per request.</summary>
    protected IReadOnlyDictionary<int, Project> TeamProjects =>
        _teamProjects ??= Store.GetProjects(Current.Team.TeamId).ToDictionary(p => p.ProjectId);

    protected IReadOnlyList<TaskCard> ToCards(IEnumerable<TaskItem> tasks)
    {
        var users = TeamUsers;
        var projects = TeamProjects;
        return tasks.Select(t => new TaskCard(
                t,
                projects.TryGetValue(t.ProjectId, out var p) ? p.ProjectName : "",
                t.AssigneeIds.Where(users.ContainsKey).Select(id => users[id]).ToList()))
            .ToList();
    }
}
