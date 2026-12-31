import 'server-only'
import { ProblemDetailsError } from '@origin/api-client'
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

/** Where visitors reach the storefront, for addresses that must be absolute. */
export const storefrontOrigin = () =>
  new URL(process.env.STOREFRONT_ORIGIN ?? 'http://localhost:3000')
