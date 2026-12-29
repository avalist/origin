import type { components } from '@origin/api-client'
import { queryOptions } from '@tanstack/react-query'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Verification = Schemas['VerificationResponse']
export type Submission = Schemas['SubmissionResponse']
export type Details = Schemas['SubmissionDetails']
export type EvidenceDocument = Schemas['DocumentResponse']
export type Agreement = Schemas['AgreementResponse']
export type PublicFacts = Schemas['PublicBrandFacts']

export const verificationQuery = queryOptions({
  queryKey: ['verification'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/verification', { signal }),
})

export const agreementQuery = queryOptions({
  queryKey: ['agreement'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/agreement', { signal }),
})

/** Marks an upload, so that the page knows while one runs. */
export const uploadKey = ['evidence-upload'] as const

export const previewQuery = queryOptions({
  queryKey: ['public-preview'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/verification/public-preview', { signal }),
})
