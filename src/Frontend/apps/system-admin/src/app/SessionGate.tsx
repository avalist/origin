import { EndSessionButton, SessionGate as AccountGate } from '@origin/account'
import { Navigate, Route, Routes } from 'react-router'
import { AuditRecordsPage } from '../features/audit-records/AuditRecordsPage'
import { BrandPage } from '../features/brands/BrandPage'
import { BrandsPage } from '../features/brands/BrandsPage'
import { CampaignPage } from '../features/campaigns/CampaignPage'
import { CampaignsPage } from '../features/campaigns/CampaignsPage'
import { EnforcementPanel } from '../features/enforcement/EnforcementPanel'
import { RecordForm } from '../features/enforcement/RecordForm'
import { FailedWorkPage } from '../features/failed-work/FailedWorkPage'
import { ListingPage } from '../features/listings/ListingPage'
import { ListingsPage } from '../features/listings/ListingsPage'
import { NoticesPage } from '../features/notices/NoticesPage'
import { NewSeasonPage, SeasonPage } from '../features/seasons/SeasonPage'
import { SeasonsPage } from '../features/seasons/SeasonsPage'
import { ActivityPage } from '../features/stage-controls/ActivityPage'
import { BrandActivities } from '../features/stage-controls/BrandActivities'
import { StorefrontPage } from '../features/storefront/StorefrontPage'
import { UpdatesPage } from '../features/updates/UpdatesPage'
import { ReviewsPage } from '../features/verification/ReviewsPage'
import { VerificationSummary } from '../features/verification/VerificationSummary'
import { StageControls } from '../features/stage-controls/StageControls'
import { TaxonomyPage } from '../features/taxonomy/TaxonomyPage'
import { AppLayout } from './AppLayout'
import { BrandVerificationPage } from './BrandVerificationPage'
import { HomePage } from './HomePage'
import { NotFoundPage } from './NotFoundPage'

export function SessionGate() {
  return (
    <AccountGate layout={AppLayout}>
      {(session) => (
        <Routes>
          <Route
            element={
              <AppLayout
                account={
                  <>
                    <span className="truncate" title={session.email}>
                      {session.email}
                    </span>
                    <EndSessionButton>ออกจากระบบ</EndSessionButton>
                  </>
                }
              />
            }
          >
            <Route index element={<HomePage />} />
            <Route path="stage-controls" element={<StageControls />} />
            <Route path="stage-controls/:activity" element={<ActivityPage />} />
            <Route path="notices" element={<NoticesPage />} />
            <Route path="failed-work" element={<FailedWorkPage />} />
            <Route path="audit-records" element={<AuditRecordsPage />} />
            <Route path="brands" element={<BrandsPage />} />
            <Route
              path="brands/:id"
              element={
                <BrandPage
                  verification={(id) => <VerificationSummary brandId={id} />}
                  activities={(id) => <BrandActivities brandId={id} />}
                  Enforcement={EnforcementPanel}
                />
              }
            />
            <Route path="brands/:id/verification" element={<BrandVerificationPage />} />
            <Route path="brands/:id/storefront" element={<StorefrontPage />} />
            <Route path="brands/:id/updates" element={<UpdatesPage RecordForm={RecordForm} />} />
            <Route path="reviews" element={<ReviewsPage />} />
            <Route path="listings" element={<ListingsPage />} />
            <Route
              path="listings/:brandId/:productId"
              element={<ListingPage Enforcement={EnforcementPanel} />}
            />
            <Route path="campaigns" element={<CampaignsPage />} />
            <Route path="campaigns/:brandId/:id" element={<CampaignPage />} />
            <Route path="seasons" element={<SeasonsPage />} />
            <Route path="seasons/new" element={<NewSeasonPage />} />
            <Route path="seasons/:id" element={<SeasonPage />} />
            <Route path="taxonomy/:category?/:field?" element={<TaxonomyPage />} />
            <Route path="setup" element={<Navigate to="/" replace />} />
            <Route path="*" element={<NotFoundPage />} />
          </Route>
        </Routes>
      )}
    </AccountGate>
  )
}
