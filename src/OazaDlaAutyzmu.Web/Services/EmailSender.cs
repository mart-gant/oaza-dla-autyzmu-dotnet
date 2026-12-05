using System.Net;
using System.Net.Mail;

namespace OazaDlaAutyzmu.Web.Services;

public class EmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(IConfiguration configuration, ILogger<EmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var smtpHost = _configuration["EmailSettings:SmtpServer"];
        var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
        var senderEmail = _configuration["EmailSettings:SenderEmail"];
        var smtpUsername = _configuration["EmailSettings:SmtpUsername"] ?? senderEmail;
        var senderPassword = _configuration["EmailSettings:SmtpPassword"];
        var senderName = _configuration["EmailSettings:SenderName"];

        if (string.IsNullOrWhiteSpace(smtpHost) || string.IsNullOrWhiteSpace(senderEmail))
        {
            throw new InvalidOperationException("Email delivery is not configured. Set EmailSettings:SmtpServer and EmailSettings:SenderEmail.");
        }

        if (string.IsNullOrWhiteSpace(smtpUsername) != string.IsNullOrWhiteSpace(senderPassword))
        {
            throw new InvalidOperationException("Configure both EmailSettings:SmtpUsername and EmailSettings:SmtpPassword, or leave both empty for an unauthenticated relay.");
        }

        using var smtpClient = new SmtpClient(smtpHost, smtpPort)
        {
            EnableSsl = true
        };

        if (!string.IsNullOrWhiteSpace(smtpUsername))
        {
            smtpClient.Credentials = new NetworkCredential(smtpUsername, senderPassword);
        }

        using var mailMessage = new MailMessage
        {
            From = new MailAddress(senderEmail, senderName),
            Subject = subject,
            Body = htmlMessage,
            IsBodyHtml = true
        };
        mailMessage.To.Add(email);

        await smtpClient.SendMailAsync(mailMessage);
        _logger.LogInformation("Email sent successfully to {Email}", email);
    }
}
