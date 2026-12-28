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

    /// <param name="id">The ID of the email.</param>
    /// <param name="address">Where it goes.</param>
    /// <param name="notice">The text.</param>
    /// <param name="link">Shown after the text.</param>
    public static EmailMessage For(Guid id, string address, NoticeText notice, string? link = null)
    {
        string[] paragraphs = [.. notice.Paragraphs, Footer];
        return new EmailMessage
        {
            Id = id,
            To = address,
            Subject = notice.Title,
            Text = string.Join("\n\n", link is null ? paragraphs : [.. notice.Paragraphs, link, Footer]) + "\n",
            Html = $"""
                <!doctype html>
                <html lang="th">
                <head><meta charset="utf-8"><title>{WebUtility.HtmlEncode(notice.Title)}</title></head>
                <body>
                <h1 style="font-size:20px">{WebUtility.HtmlEncode(notice.Title)}</h1>
                {string.Join('\n', HtmlParagraphs(notice.Paragraphs, link))}
                </body>
                </html>
                """
        };
    }

    private static IEnumerable<string> HtmlParagraphs(IReadOnlyList<string> paragraphs, string? link)
    {
        foreach (var paragraph in paragraphs)
            yield return $"<p>{WebUtility.HtmlEncode(paragraph)}</p>";
        if (link is not null)
            yield return $"""<p><a href="{WebUtility.HtmlEncode(link)}">เปิดคำเชิญ</a></p>""";
        yield return $"<p>{WebUtility.HtmlEncode(Footer)}</p>";
    }
}
