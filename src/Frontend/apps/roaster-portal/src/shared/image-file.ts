import { imageErrors } from './labels'

const maxSize = 10 * 1024 * 1024

/**
 * Why a chosen file cannot be uploaded, or nothing. The server decides, but far over the limit the connection closes
 * before its answer can be read.
 */
export function imageFileProblem(file: File) {
  if (file.size === 0 || !['image/jpeg', 'image/png'].includes(file.type))
    return imageErrors.image_invalid
  return file.size > maxSize ? imageErrors.payload_too_large : undefined
}
