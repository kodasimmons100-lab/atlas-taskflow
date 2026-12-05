using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using AtlasTaskFlow.Models;
using AtlasTaskFlow.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AtlasTaskFlow.Tests;

/// <summary>
/// Sprint 7 (production readiness) and Sprint 8 (Version 1.0): logging, configuration, error messages, the dashboard
/// panel that is polled every 15 seconds, and sending real email. Test names match docs/TESTING.md.
/// </summary>
public partial class AppIntegrationTests
{
    /// <summary>Starts another copy of the app on the same database, with extra settings and a log we can read.</summary>
    private (HttpClient Client, CapturedLog Log) StartWith(Dictionary<string, string?> settings)
    {
        var log = new CapturedLog();
        var factory = _factory.WithWebHostBuilder(b =>
        {
            b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(settings));
            b.ConfigureLogging(l => l.AddProvider(log));
        });
        _extraFactories.Add(factory);
        _cookies = new CookieContainer();
        var client = factory.CreateDefaultClient(new Uri("https://localhost"),
            new Microsoft.AspNetCore.Mvc.Testing.Handlers.RedirectHandler(),
            new Microsoft.AspNetCore.Mvc.Testing.Handlers.CookieContainerHandler(_cookies));
        return (client, log);
    }

    private readonly List<WebApplicationFactory<Program>> _extraFactories = new();

    private TaskItem AddTaskFor(int userId, string title, TaskItemStatus status, int dueInDays)
    {
        var store = Store;
        var project = store.GetProjects(BrightsideId).First(p => p.IsDefaultTasksProject);
        var task = new TaskItem
        {
            ProjectId = project.ProjectId, Title = title, Status = status, DueDate = DateTime.Today.AddDays(dueInDays),
            CreatedByUserId = userId
        };
        task.SetAssignees(new[] { userId });
        return store.AddTask(task);
    }

    private int SarahId => Store.GetUsers().Single(u => u.FullName == "Sarah Chen").UserId;

    // ---------- Observability ----------

    [Fact]
    public async Task R01_EveryRequest_IsLogged_WithStatusTimeAndUser_ButNoQueryString()
    {
        var (client, log) = StartWith(new());
        await client.PostAsync("/Account/SignIn", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = SarahEmail, ["Password"] = AtlasFactory.DemoPassword,
            ["__RequestVerificationToken"] = TokenRegex().Match(await client.GetStringAsync("/Account/SignIn")).Groups[1].Value
        }));

        await client.GetAsync("/Tasks?filter=all");

        var line = log.Messages.Last(m => m.Contains("GET /Tasks responded"));
        Assert.Matches(new Regex(@"^GET /Tasks responded 200 in \d+ ms \(user \d+\)$"), line);
        Assert.DoesNotContain("filter=all", line);
    }

    [Fact]
    public async Task R02_Startup_LogsVersionAndSettings_WithoutSecrets()
    {
        var (client, log) = StartWith(new() { ["Email:Smtp:Host"] = "smtp.example.test", ["Email:Smtp:Password"] = "SecretSmtp99" });
        await client.GetAsync("/health");

        var startup = log.Messages.Single(m => m.StartsWith("Atlas TaskFlow 1.0.0 starting."));
        Assert.Contains("Email: SMTP", startup);
        Assert.Contains("Sample accounts: on", startup);
        Assert.DoesNotContain(log.Messages, m => m.Contains("SecretSmtp99") || m.Contains(AtlasFactory.DemoPassword));
    }

    [Fact]
    public async Task R03_SqlCommands_AreNotLogged_InNormalRunning()
    {
        var (client, log) = StartWith(new());
        await client.GetAsync("/health");
        await client.GetAsync("/Account/SignIn");

        Assert.DoesNotContain(log.Messages, m => m.Contains("Executed DbCommand"));
    }

    // ---------- Error messages ----------

    [Fact]
    public async Task R04_ExpiredForm_ShowsAPlainExplanation()
    {
        // A form posted without its anti-forgery token, as happens when a page was left open across a new sign-in.
        var response = await _client.PostAsync("/Tasks/Comment/1", new FormUrlEncodedContent(new Dictionary<string, string> { ["message"] = "hi" }));

        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("That form had expired", html);
        Assert.DoesNotContain("Antiforgery", html);
    }

    [Fact]
    public async Task R05_UploadTooLarge_ShowsTheLimits()
    {
        var response = await _client.GetAsync("/Home/Status/413");
        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Contains("Those files are too large", html);
        Assert.Contains("5 MB", html);
    }

    // ---------- Performance: the polled "My tasks" panel ----------

    [Fact]
    public async Task R06_MyTasksPanel_ShowsTheTenDueSoonest_AndLinksToTheRest()
    {
        for (var i = 1; i <= 14; i++) AddTaskFor(SarahId, $"Load task {i:00}", TaskItemStatus.Assigned, i);

        var html = await _client.GetStringAsync("/Home/MyTasksPanel");

        Assert.Equal(10, Regex.Matches(html, "<a class=\"task-row").Count);
        Assert.Contains("Load task 01", html);
        Assert.DoesNotContain("Load task 14", html);
        Assert.Contains("See all my tasks", html);
        Assert.Matches(new Regex(@"Showing the 10 due soonest of 1\d\."), html);
    }

    [Fact]
    public async Task R07_MyTasksPanel_ListsOnlyMyUnfinishedTasks_InThisTeam()
    {
        AddTaskFor(SarahId, "Sarah open task", TaskItemStatus.InProgress, 3);
        AddTaskFor(SarahId, "Sarah finished task", TaskItemStatus.Completed, 3);
        AddTaskFor(Marcus.UserId, "Marcus own task", TaskItemStatus.Assigned, 3);

        var html = await _client.GetStringAsync("/Home/MyTasksPanel");

        Assert.Contains("Sarah open task", html);
        Assert.DoesNotContain("Sarah finished task", html);
        Assert.DoesNotContain("Marcus own task", html);
        Assert.DoesNotContain("Design holiday menu board", html); // Corner Bakery's work
    }

    [Fact]
    public async Task R08_Footer_ShowsTheReleaseVersion()
    {
        var html = await _client.GetStringAsync("/");
        Assert.Contains("Version 1.0.0", html);
        Assert.DoesNotContain("Sprint 6 build", html);
    }

    // ---------- Real email (DR-0017) ----------

    [Fact]
    public async Task R09_WithSmtpSettings_SignUpSendsARealConfirmationEmail()
    {
        using var smtp = new FakeSmtpServer();
        var (client, _) = StartWith(new()
        {
            ["Email:Smtp:Host"] = "127.0.0.1", ["Email:Smtp:Port"] = smtp.Port.ToString(), ["Email:Smtp:EnableSsl"] = "false",
            ["Email:From"] = "atlas@atlas.example"
        });

        var token = TokenRegex().Match(await client.GetStringAsync("/Account/Register")).Groups[1].Value;
        var response = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["FullName"] = "Mail Tester", ["Email"] = "mail.tester@atlas.example", ["Password"] = "MailTest2026",
            ["ConfirmPassword"] = "MailTest2026", ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var message = await smtp.NextMessageAsync();
        Assert.Contains("RCPT TO:<mail.tester@atlas.example>", message);
        Assert.Contains("Confirm your Atlas TaskFlow email", message);
        Assert.Contains("/Account/ConfirmEmail?userId=", message);
    }

    [Fact]
    public async Task R10_MailServerDown_SignUpStillWorks_AndTheFailureIsLogged()
    {
        var closedPort = FakeSmtpServer.UnusedPort();
        var (client, log) = StartWith(new()
        {
            ["Email:Smtp:Host"] = "127.0.0.1", ["Email:Smtp:Port"] = closedPort.ToString(), ["Email:Smtp:EnableSsl"] = "false",
            ["Email:From"] = "atlas@atlas.example"
        });

        var token = TokenRegex().Match(await client.GetStringAsync("/Account/Register")).Groups[1].Value;
        var response = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["FullName"] = "Offline Mail", ["Email"] = "offline.mail@atlas.example", ["Password"] = "MailTest2026",
            ["ConfirmPassword"] = "MailTest2026", ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/Workspace", PathOf(response));
        Assert.Contains(log.Messages, m => m.StartsWith("Couldn't send email \"Confirm your Atlas TaskFlow email\""));
    }

    [Fact]
    public void R11_WithoutSmtpSettings_EmailsGoToTheLog()
    {
        Assert.IsType<LogEmailSender>(_factory.Services.GetRequiredService<IEmailSender>());
    }
}

/// <summary>Collects log messages from the app under test.</summary>
public sealed class CapturedLog : ILoggerProvider
{
    public ConcurrentQueue<string> Queue { get; } = new();
    public IReadOnlyList<string> Messages => Queue.ToList();
    public ILogger CreateLogger(string categoryName) => new Logger(this);
    public void Dispose() { }

    private sealed class Logger(CapturedLog owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => owner.Queue.Enqueue(formatter(state, exception));
    }
}

/// <summary>A tiny SMTP server on localhost that accepts one conversation at a time and keeps what it was sent.</summary>
public sealed class FakeSmtpServer : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly Task _loop;
    private readonly ConcurrentQueue<string> _messages = new();
    private readonly CancellationTokenSource _stop = new();

    public FakeSmtpServer()
    {
        _listener.Start();
        _loop = Task.Run(AcceptLoop);
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public static int UnusedPort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    public async Task<string> NextMessageAsync()
    {
        for (var i = 0; i < 100; i++)
        {
            if (_messages.TryDequeue(out var m)) return m;
            await Task.Delay(100);
        }
        throw new TimeoutException("No email arrived at the fake SMTP server.");
    }

    private async Task AcceptLoop()
    {
        while (!_stop.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await _listener.AcceptTcpClientAsync(_stop.Token); }
            catch { return; }
            using (client)
            {
                var stream = client.GetStream();
                var reader = new StreamReader(stream, Encoding.ASCII);
                var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
                var transcript = new StringBuilder();
                await writer.WriteLineAsync("220 fake.smtp ready");
                var inData = false;
                while (await reader.ReadLineAsync() is { } line)
                {
                    transcript.AppendLine(line);
                    if (inData)
                    {
                        if (line == ".") { inData = false; await writer.WriteLineAsync("250 OK"); }
                        continue;
                    }
                    var cmd = line.Length >= 4 ? line[..4].ToUpperInvariant() : line.ToUpperInvariant();
                    switch (cmd)
                    {
                        case "EHLO": await writer.WriteLineAsync("250 fake.smtp"); break;
                        case "HELO": await writer.WriteLineAsync("250 fake.smtp"); break;
                        case "DATA": inData = true; await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>"); break;
                        case "QUIT": await writer.WriteLineAsync("221 Bye"); goto done;
                        default: await writer.WriteLineAsync("250 OK"); break;
                    }
                }
                done:
                _messages.Enqueue(DecodeQuotedPrintable(transcript.ToString()));
            }
        }
    }

    // System.Net.Mail may send the body as quoted-printable; undo the soft line breaks and =XX codes for assertions.
    private static string DecodeQuotedPrintable(string s) =>
        Regex.Replace(s.Replace("=\r\n", "").Replace("=\n", ""), "=([0-9A-F]{2})", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
    }
}

public partial class AppIntegrationTests
{
    [Fact]
    public async Task R12_TaskFiles_ShowTheirRealSize()
    {
        // Found in the Version 1.0 walkthrough: every file was listed as "0 B".
        var task = SeededTask("Design spring promo banner"); // In Progress, assigned to Marcus
        await SignInAsAsync(MarcusEmail);
        var token = await GetTokenAsync($"/Tasks/Details/{task.TaskId}");
        var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(new byte[3000]), "files", "banner.png" },
            { new StringContent(token), "__RequestVerificationToken" }
        };
        await _client.PostAsync($"/Tasks/Submit/{task.TaskId}", form);

        var html = await _client.GetStringAsync($"/Tasks/Details/{task.TaskId}");
        Assert.Contains("banner.png", html);
        Assert.Contains("2 KB", html);
        Assert.DoesNotContain("· 0 B", html);
    }
}
