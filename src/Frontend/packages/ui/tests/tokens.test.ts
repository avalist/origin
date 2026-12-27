import { expect, test } from 'vitest'
import design from '../../../../../DESIGN.md?raw'
import styles from '../src/styles.css?raw'

/** Reads `name: "value"` pairs from one section of the DESIGN.md front matter. */
function section(name: string, indent = 2): [string, string][] {
  const frontMatter = design.replaceAll('\r', '').split('\n---')[0] ?? ''
  const parent = ' '.repeat(indent - 2)
  const body =
    frontMatter.split(`\n${parent}${name}:\n`)[1]?.split(new RegExp(`\\n(?! {${indent}})`))[0] ?? ''
  const pairs = body.matchAll(new RegExp(`^ {${indent}}([\\w-]+): "?([^"\\n]+)"?$`, 'gm'))
  return [...pairs].map(([, key = '', value = '']) => [key, value])
}

test('colours match DESIGN.md', () => {
  const colors = section('colors')
  expect(colors.length).toBeGreaterThan(20)
  for (const [name, value] of colors) expect(styles).toContain(`--color-${name}: ${value};`)
})

test('corners match DESIGN.md', () => {
  const rounded = section('rounded')
  expect(rounded.map(([name]) => name)).toEqual(['thumb', 'plate', 'panel', 'pill'])
  for (const [name, value] of rounded) expect(styles).toContain(`--radius-${name}: ${value};`)
})

test.each(['display', 'headline', 'title', 'body'])('%s text matches DESIGN.md', (name) => {
  const type = Object.fromEntries(section(name, 4))
  expect(type.fontFamily).toBe('Anuphan, Noto Sans Thai, sans-serif')
  expect(styles).toContain(`--text-${name}: ${type.fontSize};`)
  expect(styles).toContain(`--text-${name}--line-height: ${type.lineHeight};`)
  expect(styles).toContain(`--text-${name}--font-weight: ${type.fontWeight};`)
})

test('uses Anuphan, then Noto Sans Thai', () => {
  expect(styles).toContain("--font-sans: 'Anuphan Variable', 'Noto Sans Thai', sans-serif;")
})
