using System.Diagnostics;
using AtlasTaskFlow.Security;

namespace AtlasTaskFlow.Diagnostics;

/// <summary>
/// Sprint 7 observability: writes one line to the log for every page or form request, for example
/// <c>GET /Tasks/Details/3 responded 200 in 14 ms (user 2)</c>. Slow requests (over Atlas:SlowRequestMs, 1000 ms by
/// default) and server errors are logged as warnings, so they stand out in the Azure log stream.
///
/// The line carries the request's RequestId through the logging scope, which is the same id the error page shows a
/// user, so "I got an error, the id was ..." can be matched to the log. It never logs query strings, form fields or
/// cookies, because those can hold personal data or one-time tokens.
/// </summary>
public class RequestLogMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLogMiddleware> _logger;
    private readonly int _slowMs;

    public RequestLogMiddleware(RequestDelegate next, ILogger<RequestLogMiddleware> logger, IConfiguration config)
    {
        _next = next;
        _logger = logger;
        _slowMs = config.GetValue("Atlas:SlowRequestMs", 1000);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var timer = Stopwatch.StartNew();
        var failed = false;
        try
        {
            await _next(context);
        }
        catch
        {
            failed = true;
            throw;
        }
        finally
        {
            timer.Stop();
            var status = failed ? StatusCodes.Status500InternalServerError : context.Response.StatusCode;
            var user = context.User.FindFirst(AtlasClaimsFactory.UserIdClaim)?.Value ?? "-";
            var level = status >= 500 || timer.ElapsedMilliseconds > _slowMs ? LogLevel.Warning : LogLevel.Information;
            _logger.Log(level, "{Method} {Path} responded {Status} in {ElapsedMs} ms (user {User})",
                context.Request.Method, context.Request.Path.Value, status, timer.ElapsedMilliseconds, user);
        }
    }
}
