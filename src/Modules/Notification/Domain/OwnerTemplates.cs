namespace Origin.Modules.Notification.Domain;

/// <summary>
/// The text of emails to the owner of a brand. It says only that there is news, never what it is, and names no
/// brand or product. Add a version instead of editing one that has been released.
/// </summary>
internal static class OwnerTemplates
{
    public const string VerificationResult = "verification_result";
    public const string ChannelResult = "channel_result";
    public const string ListingResult = "listing_result";
    public const string CampaignResult = "campaign_result";
    public const string EnforcementNews = "enforcement_news";
    public const string InactivityNews = "inactivity_news";

    private const string SignInV1 = "โปรดเข้าสู่ระบบพอร์ทัลแบรนด์เพื่อดูรายละเอียด";

    public static NoticeText Write(string key) => key switch
    {
        VerificationResult => new NoticeText(
            "มีผลใหม่เกี่ยวกับการตรวจสอบแบรนด์ของคุณ",
            ["มีผลใหม่เกี่ยวกับการตรวจสอบแบรนด์ของคุณบน Coffee Collective", SignInV1]),
        ChannelResult => new NoticeText(
            "มีข่าวเกี่ยวกับช่องทางของแบรนด์คุณ",
            ["มีข่าวเกี่ยวกับช่องทางของแบรนด์คุณบน Coffee Collective", SignInV1]),
        ListingResult => new NoticeText(
            "มีข่าวเกี่ยวกับสินค้าของแบรนด์คุณ",
            ["มีข่าวเกี่ยวกับสินค้าของแบรนด์คุณบน Coffee Collective", SignInV1]),
        CampaignResult => new NoticeText(
            "มีข่าวเกี่ยวกับแคมเปญของแบรนด์คุณ",
            ["มีข่าวเกี่ยวกับแคมเปญของแบรนด์คุณบน Coffee Collective", SignInV1]),
        EnforcementNews or InactivityNews => new NoticeText(
            "มีข่าวเกี่ยวกับแบรนด์ของคุณ",
            ["มีข่าวเกี่ยวกับแบรนด์ของคุณบน Coffee Collective", SignInV1]),
        _ => throw new ArgumentException("There is no such template.", nameof(key))
    };
}
