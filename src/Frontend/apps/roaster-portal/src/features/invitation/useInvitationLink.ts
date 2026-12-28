import { useEffect, useState } from 'react'
import { useLocation, useNavigate } from 'react-router'

/**
 * Takes the token of an invitation link off the address bar and keeps it only in memory, so that it stays out of the
 * history. Opening another link while the portal is open replaces it.
 */
export function useInvitationLink() {
  const { pathname, hash } = useLocation()
  const navigate = useNavigate()
  const [token, setToken] = useState<string>()
  const arrived = pathname === '/invitation' ? hash.slice(1) : ''

  if (arrived && arrived !== token) setToken(arrived)
  useEffect(() => {
    if (arrived) void navigate('/invitation', { replace: true })
  }, [arrived, navigate])

  return { token: arrived || token, forget: () => setToken(undefined) }
}
