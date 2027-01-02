import type { NextRequest } from 'next/server'
import { answerSave } from '../../../features/saved/answer-save'

export const POST = (request: NextRequest) =>
  answerSave(request, (api, productId) =>
    api.delete('/api/v1/consumer/favorites/{productId}', { path: { productId } }),
  )
