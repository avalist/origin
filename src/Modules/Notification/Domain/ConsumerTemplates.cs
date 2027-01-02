using Origin.BuildingBlocks.Consumers;

namespace Origin.Modules.Notification.Domain;

/// <summary>
/// The text of emails to consumers. The code is never in the title, because phones show titles on a locked screen.
/// Add a version instead of editing one that has been released.
/// </summary>
internal static class ConsumerTemplates
{
    public static NoticeText Write(ConsumerMail mail) => CodeV1(mail);

    private static NoticeText CodeV1(ConsumerMail mail) => new(
        "รหัสสำหรับเข้าสู่ระบบ Coffee Collective",
        [
            $"ใช้รหัสนี้ในเบราว์เซอร์ที่คุณขอรหัส ใช้ได้ครั้งเดียว และหมดอายุเมื่อ {NoticeTemplates.TimeV1(mail.ExpiresAt)}",
            mail.Code,
            "หากคุณไม่ได้ขอรหัสนี้ ไม่ต้องดำเนินการใด ๆ และอย่าบอกรหัสนี้แก่ผู้อื่น"
        ]);
}
