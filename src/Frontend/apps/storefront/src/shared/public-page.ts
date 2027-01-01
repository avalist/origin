import 'server-only'
import { ApiConnectionError, ProblemDetailsError } from '@origin/api-client'
import type { Metadata } from 'next'
import { notFound } from 'next/navigation'

/** Shown beside every link to a brand's channel. */
export const channelNotice =
  'การซื้อ ชำระเงิน จัดส่ง และคืนเงิน เป็นเรื่องระหว่างคุณกับร้าน นอก Coffee Collective เราไม่ได้ตรวจว่าช่องทางนี้เป็นของร้าน'

/**
 * Waits for what a public page shows. The API refuses everything that may not be shown with one code, and the visitor
 * gets the 404 page. Any other failure is thrown, so that the page answers 500 without any facts.
 */
export async function findPage<T>(answer: Promise<T>): Promise<T> {
  try {
    return await answer
  } catch (error) {
    if (error instanceof ProblemDetailsError && error.code === 'page_unknown') notFound()
    throw error
  }
}

/** Waits for something that the page can do without. If the API fails, there is nothing of it. */
export async function findExtra<T>(answer: Promise<T[]>): Promise<T[]> {
  try {
    return await answer
  } catch (error) {
    const isApiFailure = error instanceof ApiConnectionError || error instanceof ProblemDetailsError
    if (!isApiFailure) throw error
    // The page still renders, so this log is the only sign of the failure on the server.
    if (!(error instanceof ProblemDetailsError && error.code === 'page_unknown'))
      console.error('A part of a page could not be loaded.', error)
    return []
  }
}

/** What search engines and link previews read about a public page. The root layout keeps it out of search results. */
export function pageMetadata(page: {
  title: string
  description: string
  imageUrl?: string
}): Metadata {
  const { title, imageUrl } = page
  const description = page.description.replace(/\s+/g, ' ').trim()
  return {
    // Where visitors reach the storefront. The address of the image must be absolute.
    metadataBase: new URL(process.env.STOREFRONT_ORIGIN ?? 'http://localhost:3000'),
    title,
    description,
    openGraph: {
      type: 'website',
      siteName: 'Coffee Collective',
      locale: 'th_TH',
      title,
      description,
      images: imageUrl ? [imageUrl] : [],
    },
  }
}
