using System.Globalization;

namespace Origin.Modules.Notification.Domain;

internal sealed record NoticeText(string Title, IReadOnlyList<string> Paragraphs);

/// <summary>
/// One version of the text for one kind of event. Never edit a version that has been released: add the next one, or
/// notices that exist already would read differently.
/// </summary>
internal sealed record NoticeTemplate(string Key, int Version, Func<Notice, NoticeText> Write);

internal sealed class NoticeTemplates(IReadOnlyList<NoticeTemplate> templates)
{
    public const string ActivityPaused = "activity_paused";
    public const string ActivityReopened = "activity_reopened";
    public const string VerificationSubmitted = "verification_submitted";
    public const string ChannelSubmitted = "channel_submitted";
    public const string ListingSubmitted = "listing_submitted";
    public const string CampaignSubmitted = "campaign_submitted";
    public const string CampaignOutdated = "campaign_outdated";

    private static readonly string[] Months =
    [
        "มกราคม", "กุมภาพันธ์", "มีนาคม", "เมษายน", "พฤษภาคม", "มิถุนายน",
        "กรกฎาคม", "สิงหาคม", "กันยายน", "ตุลาคม", "พฤศจิกายน", "ธันวาคม"
    ];

    public static IReadOnlyList<NoticeTemplate> Current { get; } =
    [
        new(ActivityPaused, 1, notice => new NoticeText(
            $"หยุดกิจกรรมชั่วคราว: {NameV1(notice)}",
            [
                $"กิจกรรม “{NameV1(notice)}” ถูกหยุดชั่วคราวเมื่อ {TimeV1(notice.OccurredAt)}",
                "ดูสถานะล่าสุดและรายละเอียดได้ในพอร์ทัลผู้ดูแลระบบ"
            ])),
        new(ActivityReopened, 1, notice => new NoticeText(
            $"ยกเลิกการหยุดกิจกรรมแล้ว: {NameV1(notice)}",
            [
                $"การหยุดกิจกรรม “{NameV1(notice)}” ถูกยกเลิกเมื่อ {TimeV1(notice.OccurredAt)}",
                "กิจกรรมจะทำงานได้เฉพาะเมื่อการอนุมัติยังมีผล ดูสถานะล่าสุดและรายละเอียดได้ในพอร์ทัลผู้ดูแลระบบ"
            ])),
        new(VerificationSubmitted, 1, notice => new NoticeText(
            "มีแบรนด์รอการตรวจสอบ",
            [
                $"มีแบรนด์ส่งข้อมูลให้ตรวจสอบเมื่อ {TimeV1(notice.OccurredAt)}",
                "ดูรายละเอียดและตัดสินได้ในพอร์ทัลผู้ดูแลระบบ"
            ])),
        new(ChannelSubmitted, 1, notice => new NoticeText(
            "มีช่องทางของแบรนด์รอการตรวจสอบ",
            [
                $"มีแบรนด์ขอให้ตรวจสอบช่องทางเมื่อ {TimeV1(notice.OccurredAt)}",
                "ดูรายละเอียดและตัดสินได้ในพอร์ทัลผู้ดูแลระบบ"
            ])),
        new(ChannelSubmitted, 2, notice => new NoticeText(
            "มีช่องทางของแบรนด์อยู่ระหว่างตรวจสอบ",
            [
                $"มีช่องทางของแบรนด์เข้าสู่การตรวจสอบเมื่อ {TimeV1(notice.OccurredAt)} และจะไม่แสดงจนกว่าจะผ่าน",
                "ดูรายละเอียดและตัดสินได้ในพอร์ทัลผู้ดูแลระบบ"
            ])),
        new(ListingSubmitted, 1, notice => new NoticeText(
            "มีสินค้ารอการตรวจสอบ",
            [
                $"มีแบรนด์ส่งสินค้าให้ตรวจสอบเมื่อ {TimeV1(notice.OccurredAt)}",
                "ดูรายละเอียดและตัดสินได้ในพอร์ทัลผู้ดูแลระบบ"
            ])),
        new(ListingSubmitted, 2, notice => new NoticeText(
            "มีสินค้าอยู่ระหว่างตรวจสอบ",
            [
                $"มีสินค้าเข้าสู่การตรวจสอบเมื่อ {TimeV1(notice.OccurredAt)} และจะไม่แสดงจนกว่าจะผ่าน",
                "ดูรายละเอียดและตัดสินได้ในพอร์ทัลผู้ดูแลระบบ"
            ])),
        new(CampaignSubmitted, 1, notice => new NoticeText(
            "มีแคมเปญรอการตรวจสอบ",
            [
                $"มีแบรนด์ส่งแคมเปญให้ตรวจสอบเมื่อ {TimeV1(notice.OccurredAt)}",
                "ดูรายละเอียดและตัดสินได้ในพอร์ทัลผู้ดูแลระบบ"
            ])),
        new(CampaignOutdated, 1, notice => new NoticeText(
            "มีแคมเปญต้องอนุมัติอีกครั้ง",
            [$"สินค้าในแคมเปญมีฉบับใหม่เมื่อ {TimeV1(notice.OccurredAt)} แคมเปญจึงไม่แสดงจนกว่าจะอนุมัติอีกครั้ง"]))
    ];

    /// <summary>The version for new notices.</summary>
    public int Latest(string key) => templates.Where(template => template.Key == key).Max(template => template.Version);

    public NoticeText Write(Notice notice) =>
        templates.Single(template => template.Key == notice.TemplateKey && template.Version == notice.TemplateVersion).Write(notice);

    // Part of version 1, like its text. The brand itself is never named.
    private static string NameV1(Notice notice)
    {
        var name = notice.Activity switch
        {
            "brand_onboarding" => "การรับแบรนด์เข้าร่วม",
            "public_publishing" => "การเผยแพร่ต่อสาธารณะ",
            "campaigns" => "แคมเปญ",
            "visitor_events" => "การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม",
            "consumer_accounts" => "บัญชีผู้บริโภค",
            "complaint_access" => "ช่องทางร้องเรียน",
            "appeal_access" => "ช่องทางอุทธรณ์",
            _ => throw new ArgumentException("The activity has no Thai name.", nameof(notice))
        };
        return notice.IsForOneBrand ? $"{name} (เฉพาะแบรนด์หนึ่ง)" : name;
    }

    // Written out because the Thai culture data differs between systems. Thailand has no daylight saving time.
    internal static string TimeV1(DateTimeOffset time)
    {
        var local = time.ToOffset(TimeSpan.FromHours(7));
        return string.Create(CultureInfo.InvariantCulture,
            $"{local.Day} {Months[local.Month - 1]} {local.Year + 543} เวลา {local:HH:mm} น.");
    }
}
