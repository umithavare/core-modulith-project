using BaseProject.SharedKernel.Interfaces;
using Microsoft.Extensions.Logging;

namespace BaseProject.Infrastructure.Notifications;

/// <summary>
/// Default email service that logs emails instead of sending them.
/// Replace this with a real SMTP/SendGrid/SES implementation in production.
/// This exists so modules can depend on INotificationService from day one.
/// </summary>
public sealed class LogEmailService(
    ILogger<LogEmailService> logger) : INotificationService
{
    public Task SendEmailAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "[EMAIL] To: {To} | Subject: {Subject} | IsHtml: {IsHtml} | From: {From}",
            message.To,
            message.Subject,
            message.IsHtml,
            message.From ?? "default");

        logger.LogDebug("[EMAIL] Body: {Body}", message.Body);

        return Task.CompletedTask;
    }

    public async Task SendBulkEmailAsync(
        IEnumerable<EmailMessage> messages,
        CancellationToken cancellationToken = default)
    {
        foreach (var message in messages)
        {
            await SendEmailAsync(message, cancellationToken);
        }
    }
}
