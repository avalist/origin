import { createApiClient } from '@origin/api-client'

export const api = createApiClient({ csrfPath: '/api/v1/brand/auth/csrf' })
