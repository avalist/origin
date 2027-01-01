const names: Record<string, string> = {
  origin: 'แหล่งปลูก',
  process: 'กระบวนการแปรรูป',
  roast: 'ระดับการคั่ว',
  type: 'ประเภท',
  processing: 'วิธีผลิต',
  intended_use: 'การใช้งาน',
  cacao_origin: 'แหล่งปลูกโกโก้',
}

/** A code that is not known here has no name, because consumers cannot read codes. */
export const attributeName = (code: string): string | undefined => names[code]
