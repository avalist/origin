using Origin.BuildingBlocks.Consumers;

namespace Origin.Modules.Notification.Domain;

/// <summary>
/// The text of emails to consumers. The code is never in the title, because phones show titles on a locked screen.
/// Add a version instead of editing one that has been released.
/// </summary>
internal static class ConsumerTemplates
{
    public static NoticeText Write(ConsumerMail mail) => mail.Kind switch
    {
        ConsumerMailKind.Code => CodeV1(mail),
        ConsumerMailKind.EmailChanged => EmailChangedV1(),
        ConsumerMailKind.AccountDeleted => AccountDeletedV1(),
        _ => throw new InvalidOperationException("Unknown kind of email.")
    };

    private static NoticeText CodeV1(ConsumerMail mail) => new(
        "รหัสยืนยันอีเมลของคุณกับ Coffee Collective",
        [
            $"ใช้รหัสนี้ในเบราว์เซอร์ที่คุณขอรหัส ใช้ได้ครั้งเดียว และหมดอายุเมื่อ {NoticeTemplates.TimeV1(mail.ExpiresAt!.Value)}",
            mail.Code!,
            "หากคุณไม่ได้ขอรหัสนี้ ไม่ต้องดำเนินการใด ๆ และอย่าบอกรหัสนี้แก่ผู้อื่น"
        ]);

    // Does not name the new address, because someone else may read this mailbox.
    private static NoticeText EmailChangedV1() => new(
        "อีเมลของบัญชี Coffee Collective ของคุณถูกเปลี่ยนแล้ว",
        [
            "บัญชีที่เคยใช้อีเมลนี้เปลี่ยนไปใช้อีเมลอื่นแล้ว อีเมลนี้จึงใช้เข้าสู่ระบบบัญชีเดิมไม่ได้อีก",
            "หากคุณเป็นผู้เปลี่ยน ไม่ต้องดำเนินการใด ๆ",
            "หากคุณไม่ได้เป็นผู้เปลี่ยน อาจมีผู้อื่นเข้าถึงบัญชีของคุณ หากคุณยังเข้าสู่ระบบอยู่หรือเข้าสู่ระบบด้วยวิธีอื่นได้ ให้เปลี่ยนอีเมลกลับและออกจากระบบทุกอุปกรณ์"
        ]);

    private static NoticeText AccountDeletedV1() => new(
        "ลบบัญชี Coffee Collective ของคุณแล้ว",
        [
            "บัญชีที่ใช้อีเมลนี้ถูกลบถาวรแล้ว และกู้คืนไม่ได้",
            "นี่คืออีเมลฉบับสุดท้ายเกี่ยวกับบัญชีนี้ เราจะลบอีเมลของคุณออกจากระบบหลังจากส่งข้อความนี้",
            "หากต้องการใช้งานอีกครั้ง คุณเปิดบัญชีใหม่ด้วยอีเมลเดิมได้"
        ]);
}
