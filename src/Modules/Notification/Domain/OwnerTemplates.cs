namespace Origin.Modules.Notification.Domain;

/// <summary>
/// The text of emails to the owner of a brand. It says only that there is a result, never which one, and names no
/// brand or product. Add a version instead of editing one that has been released.
/// </summary>
internal static class OwnerTemplates
{
    public const string VerificationResult = "verification_result";
    public const string ChannelResult = "channel_result";
    public const string ListingResult = "listing_result";

    private const string SignInV1 = "โปรดเข้าสู่ระบบพอร์ทัลแบรนด์เพื่อดูรายละเอียด";

    public static NoticeText Write(string key) => key switch
    {
        VerificationResult => new NoticeText(
            "มีผลใหม่เกี่ยวกับการตรวจสอบแบรนด์ของคุณ",
            ["มีผลใหม่เกี่ยวกับการตรวจสอบแบรนด์ของคุณบน Coffee Collective", SignInV1]),
        ChannelResult => new NoticeText(
            "มีผลใหม่เกี่ยวกับการตรวจสอบช่องทางของแบรนด์คุณ",
            ["มีผลใหม่เกี่ยวกับการตรวจสอบช่องทางของแบรนด์คุณบน Coffee Collective", SignInV1]),
        ListingResult => new NoticeText(
            "มีผลใหม่เกี่ยวกับการตรวจสอบสินค้าของแบรนด์คุณ",
            ["มีผลใหม่เกี่ยวกับการตรวจสอบสินค้าของแบรนด์คุณบน Coffee Collective", SignInV1]),
        _ => throw new ArgumentException("There is no such template.", nameof(key))
    };
}
