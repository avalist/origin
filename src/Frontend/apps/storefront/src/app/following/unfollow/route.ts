import type { NextRequest } from 'next/server'
import { answerSave } from '../../../features/saved/answer-save'

export const POST = (request: NextRequest) =>
  answerSave(request, (api, brandId) =>
    api.delete('/api/v1/consumer/follows/{brandId}', { path: { brandId } }),
  )
