using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Origin.Modules.Notification.Domain;

namespace Origin.Modules.Notification.Infrastructure.Email.Smtp;

/// <summary>Makes one connection for each email. MailKit's exceptions contain the address, so none of them leaves.</summary>
internal sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    private const string SenderName = "Coffee Collective";

    public async Task<EmailOutcome> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var content = Compose(message, settings);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(settings.SendTimeout);
        using var client = new SmtpClient { LocalDomain = settings.SendingHost };
        var progress = new ContentProgress();
        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, settings.Tls switch
            {
                SmtpTls.StartTls => SecureSocketOptions.StartTls,
                SmtpTls.Implicit => SecureSocketOptions.SslOnConnect,
                _ => SecureSocketOptions.None
            }, limit.Token);
            if (!string.IsNullOrEmpty(settings.UserName))
                await client.AuthenticateAsync(settings.UserName, settings.Password!, limit.Token);
            await client.SendAsync(content, limit.Token, progress);
        }
        catch (SmtpCommandException exception)
        {
            // Only a refusal of this recipient or this message is final. Others can come from our own setup.
            var status = (int)exception.StatusCode;
            var isFinal = status >= 500
                && exception.ErrorCode is SmtpErrorCode.RecipientNotAccepted or SmtpErrorCode.MessageNotAccepted;
            return new EmailOutcome(
                isFinal ? EmailAttemptResult.Rejected : EmailAttemptResult.TemporaryFailure, $"smtp_{status}");
        }
        catch (AuthenticationException)
        {
            return new EmailOutcome(EmailAttemptResult.TemporaryFailure, "authentication");
        }
        // The second one means that the server does not offer STARTTLS.
        catch (Exception exception) when (exception is SslHandshakeException
            || (exception is NotSupportedException && !client.IsConnected))
        {
            return new EmailOutcome(EmailAttemptResult.TemporaryFailure, "tls");
        }
        catch (Exception exception) when (exception is OperationCanceledException or TimeoutException)
        {
            return progress.NoAnswer("timeout");
        }
        catch (Exception exception) when (exception is IOException or SocketException or ProtocolException
            or ServiceNotConnectedException)
        {
            return progress.NoAnswer("connection");
        }

        try
        {
            await client.DisconnectAsync(quit: true, limit.Token);
        }
        catch (Exception)
        {
            // The server has the message already.
        }

        return new EmailOutcome(EmailAttemptResult.Accepted, "smtp_250");
    }

    private static MimeMessage Compose(EmailMessage message, SmtpOptions settings)
    {
        var content = new MimeMessage
        {
            MessageId = $"{message.Id:N}@{settings.SendingHost}",
            // Otherwise the time zone of this machine would show.
            Date = DateTimeOffset.UtcNow,
            Subject = message.Subject,
            Body = new BodyBuilder { TextBody = message.Text, HtmlBody = message.Html }.ToMessageBody()
        };
        content.From.Add(new MailboxAddress(SenderName, settings.SenderAddress));
        content.To.Add(new MailboxAddress(name: null, message.To));
        // Stops automatic replies, such as an out-of-office note.
        content.Headers.Add(HeaderId.AutoSubmitted, "auto-generated");
        return content;
    }

    /// <summary>Notices the first byte of content. After it, no answer does not mean that the email was not sent.</summary>
    private sealed class ContentProgress : ITransferProgress
    {
        private volatile bool _started;

        public void Report(long bytesTransferred, long totalSize) => _started = true;

        public void Report(long bytesTransferred) => _started = true;

        public EmailOutcome NoAnswer(string code) =>
            new(_started ? EmailAttemptResult.Unknown : EmailAttemptResult.TemporaryFailure, code);
    }
}
