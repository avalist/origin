import { EndSessionButton, SessionGate as AccountGate } from '@origin/account'
import { Navigate, Route, Routes } from 'react-router'
import { CampaignPage } from '../features/campaigns/CampaignPage'
import { CampaignsPage } from '../features/campaigns/CampaignsPage'
import { ChannelsPage } from '../features/channels/ChannelsPage'
import { AcceptInvitation } from '../features/invitation/AcceptInvitation'
import { InvitationEntry } from '../features/invitation/InvitationEntry'
import { useInvitationLink } from '../features/invitation/useInvitationLink'
import { ProductPage } from '../features/products/ProductPage'
import { ProductsPage } from '../features/products/ProductsPage'
import { RevisionPage } from '../features/products/RevisionPage'
import { StorefrontPage } from '../features/storefront/StorefrontPage'
import { TeamPage } from '../features/team/TeamPage'
import { UpdatesPage } from '../features/updates/UpdatesPage'
import { VerificationPage } from '../features/verification/VerificationPage'
import { AccountName, AppLayout } from './AppLayout'
import { HomePage } from './HomePage'
import { NotFoundPage } from './NotFoundPage'

export function SessionGate() {
  // Above the gate, so that the invitation survives the steps of signing in.
  const { token, forget } = useInvitationLink()

  return (
    <AccountGate
      layout={AppLayout}
      signedOutRoutes={<Route path="invitation" element={<InvitationEntry token={token} />} />}
    >
      {(session) => (
        <Routes>
          <Route
            element={
              <AppLayout
                account={
                  <>
                    <AccountName email={session.email} />
                    <EndSessionButton>ออกจากระบบ</EndSessionButton>
                  </>
                }
              />
            }
          >
            {/* Signing in from another step can end here while an invitation is still waiting. */}
            <Route index element={token ? <Navigate to="/invitation" replace /> : <HomePage />} />
            <Route
              path="invitation"
              element={<AcceptInvitation token={token} email={session.email} forget={forget} />}
            />
            <Route path="verification" element={<VerificationPage />} />
            <Route path="campaigns" element={<CampaignsPage />} />
            {/* Also for `new`, so that the form stays as it is when the first save gives the request its ID. */}
            <Route path="campaigns/:id" element={<CampaignPage />} />
            <Route path="channels" element={<ChannelsPage />} />
            <Route path="products" element={<ProductsPage />} />
            <Route path="products/:id" element={<ProductPage />} />
            <Route path="products/:id/revisions/:revisionId" element={<RevisionPage />} />
            <Route path="storefront" element={<StorefrontPage />} />
            {/* The page used to have a preview of its own. */}
            <Route path="storefront/preview" element={<Navigate to="/storefront" replace />} />
            <Route path="updates" element={<UpdatesPage />} />
            <Route path="team" element={<TeamPage />} />
            <Route path="setup" element={<Navigate to="/" replace />} />
            <Route path="*" element={<NotFoundPage />} />
          </Route>
        </Routes>
      )}
    </AccountGate>
  )
}
