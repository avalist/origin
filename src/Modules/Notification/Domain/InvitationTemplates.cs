using Origin.BuildingBlocks.Invitations;

namespace Origin.Modules.Notification.Domain;

/// <summary>
/// The text of invitation emails. It names no inviter and lists no rights. Add a version instead of editing one that
/// has been released.
/// </summary>
internal static class InvitationTemplates
{
    public static NoticeText Write(InvitationMail mail) => WriteV1(mail);

    private static NoticeText WriteV1(InvitationMail mail)
    {
        var role = mail.Role == "owner" ? "เจ้าของ" : "ทีมงาน";
        return new NoticeText(
            $"คำเชิญเข้าร่วมแบรนด์ {mail.BrandName}",
            [
                $"คุณได้รับคำเชิญให้เป็น{role}ของแบรนด์ “{mail.BrandName}” บน Coffee Collective",
                $"ลิงก์ด้านล่างใช้ได้ครั้งเดียว และหมดอายุเมื่อ {NoticeTemplates.TimeV1(mail.ExpiresAt)}",
                "หากคุณไม่ได้คาดว่าจะได้รับคำเชิญนี้ ไม่ต้องดำเนินการใด ๆ"
            ]);
    }
}
