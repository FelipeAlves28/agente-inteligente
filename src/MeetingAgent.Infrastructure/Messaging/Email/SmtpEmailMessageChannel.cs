using MailKit.Net.Smtp;
using MailKit.Security;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace MeetingAgent.Infrastructure.Messaging.Email;

/// <summary>
/// Envia e-mails via SMTP usando MailKit (RF02).
/// </summary>
public sealed class SmtpEmailMessageChannel : IMessageChannel
{
    private readonly SmtpOptions _options;
    private readonly ILogger<SmtpEmailMessageChannel> _logger;

    public SmtpEmailMessageChannel(IOptions<SmtpOptions> options, ILogger<SmtpEmailMessageChannel> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public MessageChannel Channel => MessageChannel.Email;

    public async Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        var email = new MimeMessage();
        email.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress ?? string.Empty));
        email.To.Add(MailboxAddress.Parse(message.Destination));
        email.Subject = string.IsNullOrWhiteSpace(message.Subject) ? _options.DefaultSubject : message.Subject;
        email.Body = new TextPart("plain") { Text = message.Content };

        try
        {
            using var client = new SmtpClient();

            var socketOptions = _options.UseStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.Auto;

            await client.ConnectAsync(_options.Host ?? string.Empty, _options.Port, socketOptions, cancellationToken);

            if (!string.IsNullOrWhiteSpace(_options.Username))
                await client.AuthenticateAsync(_options.Username, _options.Password ?? string.Empty, cancellationToken);

            await client.SendAsync(email, cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);

            return MessageDeliveryResult.Delivered(email.MessageId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Erro ao enviar e-mail para {Destination}.", message.Destination);
            return MessageDeliveryResult.Failed(exception.Message);
        }
    }
}
