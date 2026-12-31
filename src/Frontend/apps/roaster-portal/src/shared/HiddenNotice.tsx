import { Status } from '@origin/ui'

/** Says that an operator hides this. Staff see it too, and only the owner can read why. */
export const HiddenNotice = ({ name }: { name: string }) => (
  <p>
    <Status tone="stop">ถูกซ่อน</Status> ผู้ดูแลระบบซ่อน{name}นี้ แก้ไขและเผยแพร่ได้
    แต่จะยังไม่แสดงจนกว่าผู้ดูแลระบบจะยกเลิก เจ้าของแบรนด์ดูเหตุผลได้ที่หน้าแรก
  </p>
)
