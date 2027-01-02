const names = { google: 'Google', line: 'LINE', facebook: 'Facebook', microsoft: 'Microsoft' }

export const isProvider = (code: string) => Object.hasOwn(names, code)

export const providerName = (code: string) => (names as Record<string, string>)[code] ?? code
