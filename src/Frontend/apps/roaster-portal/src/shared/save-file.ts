import type { DownloadedFile } from '@origin/api-client'

/** Hands a file to the browser as a download, and lets go of it afterwards. */
export function saveFile({ content, name }: DownloadedFile) {
  const url = URL.createObjectURL(content)
  const link = document.createElement('a')
  link.href = url
  link.download = name
  link.click()
  // Some browsers read the address only after the click has been handled.
  setTimeout(() => URL.revokeObjectURL(url), 10_000)
}
