using System.Net;
using System.Net.Mail;

namespace AtlasTaskFlow.Security;

/// <summary>
/// Sends the account emails (confirm your email, reset your password) through an SMTP server, when one is configured
/// (DR-0017). The settings come from configuration, never from the repo:
/// <list type="bullet">
/// <item>Email:Smtp:Host and Email:Smtp:Port (587 by default), with TLS on unless Email:Smtp:EnableSsl is false</item>
/// <item>Email:Smtp:UserName and Email:Smtp:Password, if the server needs a sign-in</item>
/// <item>Email:From, the sender address</item>
/// </list>
/// On Azure these are App Service settings (for example Email__Smtp__Host). Without a host, Atlas keeps writing the
/// emails to the log instead (<see cref="LogEmailSender"/>, DR-0013).
///
/// If the mail server can't be reached, the failure is logged and the user's action still completes: they can ask
/// for the email again from the sign-in or "My teams" page.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public static bool IsConfigured(IConfiguration config) => !string.IsNullOrWhiteSpace(config["Email:Smtp:Host"]);

    public async Task SendAsync(string to, string subject, string body, string? link)
    {
        var from = _config["Email:From"];
        if (string.IsNullOrWhiteSpace(from)) from = _config["Email:Smtp:UserName"];

        using var message = new MailMessage(from!, to, subject, link is null ? body : $"{body}\n\n{link}");
        using var client = new SmtpClient(_config["Email:Smtp:Host"], _config.GetValue("Email:Smtp:Port", 587))
        {
            EnableSsl = _config.GetValue("Email:Smtp:EnableSsl", true),
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 15000
        };
        var user = _config["Email:Smtp:UserName"];
        if (!string.IsNullOrWhiteSpace(user))
            client.Credentials = new NetworkCredential(user, _config["Email:Smtp:Password"]);

        try
        {
            await client.SendMailAsync(message);
            _logger.LogInformation("Sent email \"{Subject}\".", subject);
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException or IOException)
        {
            // The person still sees the "check your email" page; the log says why nothing arrived.
            _logger.LogError(ex, "Couldn't send email \"{Subject}\" through {Host}.", subject, _config["Email:Smtp:Host"]);
        }
    }
}
