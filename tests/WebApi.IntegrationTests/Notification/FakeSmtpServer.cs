using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Origin.WebApi.IntegrationTests.Notification;

/// <summary>How the server misbehaves. The mail server that AppHost starts cannot do most of these.</summary>
public enum SmtpFault
{
    None,
    Busy,
    SilentGreeting,
    SilentRecipient,
    SenderRefused,
    UnknownUser,
    WrongPassword,
    MessageDeferred,
    MessageRefused,
    SilentAfterMessage,
    DroppedAfterMessage,
    DroppedAfterAnswer
}

/// <summary>Speaks just enough SMTP, and repeats the address in its refusals as real servers do.</summary>
internal sealed class FakeSmtpServer : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly SmtpFault _fault;
    private readonly X509Certificate2? _certificate;
    private readonly List<string> _received = [];
    private readonly CancellationTokenSource _stopped = new();

    public FakeSmtpServer(SmtpFault fault = SmtpFault.None, X509Certificate2? certificate = null)
    {
        _fault = fault;
        _certificate = certificate;
        _listener.Start();
        _ = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    /// <summary>Every line that a client sent.</summary>
    public IReadOnlyList<string> Received
    {
        get
        {
            lock (_received)
                return [.. _received];
        }
    }

    public void Dispose()
    {
        _stopped.Cancel();
        _listener.Dispose();
        _stopped.Dispose();
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
                _ = ServeAsync(await _listener.AcceptTcpClientAsync());
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException or InvalidOperationException)
        {
            // Stopped.
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        try
        {
            using (client)
            {
                Stream stream = client.GetStream();
                if (_certificate is not null)
                {
                    var encrypted = new SslStream(stream);
                    await encrypted.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = _certificate }, _stopped.Token);
                    stream = encrypted;
                }

                using var reader = new StreamReader(stream, Encoding.UTF8);
                await TalkAsync(reader, line => stream.WriteAsync(Encoding.UTF8.GetBytes(line + "\r\n"), _stopped.Token).AsTask());
            }
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException
            or System.Security.Authentication.AuthenticationException)
        {
            // The client went away, or the test ended.
        }
    }

    private async Task TalkAsync(StreamReader reader, Func<string, Task> say)
    {
        if (_fault == SmtpFault.SilentGreeting)
            await Task.Delay(Timeout.Infinite, _stopped.Token);
        if (_fault == SmtpFault.Busy)
        {
            await say("421 busy");
            return;
        }

        await say("220 fake");
        while (await ReadAsync(reader) is { } line)
        {
            switch (line[..Math.Min(4, line.Length)].ToUpperInvariant())
            {
                case "EHLO":
                    await say("250-fake\r\n250 AUTH PLAIN");
                    break;
                case "AUTH":
                    await say(_fault == SmtpFault.WrongPassword ? "535 wrong password" : "235 ok");
                    break;
                case "MAIL":
                    await say(_fault == SmtpFault.SenderRefused ? "550 sender refused" : "250 ok");
                    break;
                case "RCPT":
                    if (_fault == SmtpFault.SilentRecipient)
                        await Task.Delay(Timeout.Infinite, _stopped.Token);
                    await say(_fault == SmtpFault.UnknownUser ? $"550 5.1.1 {line[8..]} no such user" : "250 ok");
                    break;
                case "DATA":
                    if (!await TakeMessageAsync(reader, say))
                        return;
                    break;
                case "QUIT":
                    await say("221 bye");
                    return;
                default:
                    await say("250 ok");
                    break;
            }
        }
    }

    private async Task<bool> TakeMessageAsync(StreamReader reader, Func<string, Task> say)
    {
        await say("354 go on");
        string? line;
        do
            line = await ReadAsync(reader);
        while (line is not (null or "."));

        if (_fault == SmtpFault.SilentAfterMessage)
            await Task.Delay(Timeout.Infinite, _stopped.Token);
        if (_fault == SmtpFault.DroppedAfterMessage)
            return false;

        await say(_fault switch
        {
            SmtpFault.MessageDeferred => "452 try later",
            SmtpFault.MessageRefused => "554 refused as spam",
            _ => "250 stored"
        });
        return _fault != SmtpFault.DroppedAfterAnswer;
    }

    private async Task<string?> ReadAsync(StreamReader reader)
    {
        var line = await reader.ReadLineAsync(_stopped.Token);
        lock (_received)
            _received.Add(line ?? "");
        return line;
    }
}
