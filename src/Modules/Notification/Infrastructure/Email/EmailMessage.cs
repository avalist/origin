using System.Net;
using Origin.Modules.Notification.Domain;

namespace Origin.Modules.Notification.Infrastructure.Email;

/// <summary>A class and not a record, because the generated text of a record would put the address into logs.</summary>
internal sealed class EmailMessage
{
    private const string Footer = "อีเมลนี้ส่งโดยอัตโนมัติ โปรดอย่าตอบกลับ";

    /// <summary>The same for every attempt, so that a second copy can be recognized.</summary>
    public required Guid Id { get; init; }

    public required string To { get; init; }
    public required string Subject { get; init; }
    public required string Text { get; init; }
    public required string Html { get; init; }

    public static EmailMessage For(Guid id, string address, NoticeText notice)
    {
        string[] paragraphs = [.. notice.Paragraphs, Footer];
        return new EmailMessage
        {
            Id = id,
            To = address,
            Subject = notice.Title,
            Text = string.Join("\n\n", paragraphs) + "\n",
            Html = $"""
                <!doctype html>
                <html lang="th">
                <head><meta charset="utf-8"><title>{WebUtility.HtmlEncode(notice.Title)}</title></head>
                <body>
                <h1 style="font-size:20px">{WebUtility.HtmlEncode(notice.Title)}</h1>
                {string.Join('\n', paragraphs.Select(paragraph => $"<p>{WebUtility.HtmlEncode(paragraph)}</p>"))}
                </body>
                </html>
                """
        };
    }
}
