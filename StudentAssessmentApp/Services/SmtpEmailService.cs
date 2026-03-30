using System.Net;
using System.Net.Mail;
using StudentAssessmentApp.Interfaces;

namespace StudentAssessmentApp.Services;

public class SmtpEmailService:IEmailService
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
            string smtpServer = _configuration["GmailEmailSettings:SmtpServer"];
            int smtpPort = int.Parse(_configuration["GmailEmailSettings:SmtpPort"]);
            string smtpUsername = _configuration["GmailEmailSettings:SmtpUsername"];
            string appPassword = _configuration["GmailEmailSettings:AppPassword"]; // Use the generated App Password


            using (SmtpClient smtpClient = new SmtpClient(smtpServer))
            {
                smtpClient.Port = smtpPort;
                smtpClient.Credentials = new NetworkCredential(smtpUsername, appPassword);
                smtpClient.EnableSsl = true; // Enable SSL for secure email sending

                MailMessage mailMessage = new MailMessage();
                mailMessage.From = new MailAddress(smtpUsername);
                mailMessage.To.Add(toEmail);
                mailMessage.Subject = subject;
                mailMessage.Body = htmlBody;
                mailMessage.IsBodyHtml = true;
                
                await smtpClient.SendMailAsync(mailMessage);
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Unexpected error sending email to {To}", toEmail);
        }
        
    }
}