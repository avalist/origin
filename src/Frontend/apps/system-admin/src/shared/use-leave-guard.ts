import { useEffect } from 'react'
import { useBlocker } from 'react-router'

/** Holds back leaving the page while there is something unsaved. Ask the operator while the state is `blocked`. */
export function useLeaveGuard(isUnsaved: boolean) {
  // Closing or reloading the tab is outside the router. The browser asks in its own words.
  useEffect(() => {
    if (!isUnsaved) return
    const ask = (event: BeforeUnloadEvent) => event.preventDefault()
    window.addEventListener('beforeunload', ask)
    return () => window.removeEventListener('beforeunload', ask)
  }, [isUnsaved])

  // A jump to another part of the same page loses nothing.
  return useBlocker(
    ({ currentLocation, nextLocation }) =>
      isUnsaved && currentLocation.pathname !== nextLocation.pathname,
  )
}
