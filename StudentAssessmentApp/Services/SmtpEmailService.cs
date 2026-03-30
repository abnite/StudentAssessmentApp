using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using StudentAssessmentApp.Interfaces;

namespace StudentAssessmentApp.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string subject, string htmlBody)
    {
        try
        {
            var smtpServer   = _configuration["GmailEmailSettings:SmtpServer"]!;
            var smtpPort     = int.Parse(_configuration["GmailEmailSettings:SmtpPort"]!);
            var smtpUsername = _configuration["GmailEmailSettings:SmtpUsername"]!;
            var appPassword  = _configuration["GmailEmailSettings:AppPassword"]!;

            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(smtpUsername));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body    = new TextPart("html") { Text = htmlBody };

            using var client = new SmtpClient();

            // 10-second connect + auth timeout to prevent long hangs
            client.Timeout = 10_000;

            await client.ConnectAsync(smtpServer, smtpPort, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(smtpUsername, appPassword);
            await client.SendAsync(message);
            await client.DisconnectAsync(quit: true);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Unexpected error sending email to {To}", toEmail);
        }
    }
}
