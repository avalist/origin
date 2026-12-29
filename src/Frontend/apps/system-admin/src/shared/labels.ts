export const categories = ['coffee', 'tea', 'matcha', 'craft_chocolate'] as const

const categoryNames: Record<string, string> = {
  coffee: 'กาแฟ',
  tea: 'ชา',
  matcha: 'มัทฉะ',
  craft_chocolate: 'คราฟต์ช็อกโกแลต',
}

// A value from a newer API is shown as it is, so that it is never hidden.
export const categoryName = (code: string) => categoryNames[code] ?? code
