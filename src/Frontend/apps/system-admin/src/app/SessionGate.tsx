import { EndSessionButton, SessionGate as AccountGate } from '@origin/account'
import { Navigate, Route, Routes } from 'react-router'
import { BrandPage } from '../features/brands/BrandPage'
import { BrandsPage } from '../features/brands/BrandsPage'
import { StageControls } from '../features/stage-controls/StageControls'
import { AppLayout } from './AppLayout'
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
                    <span className="break-all">{session.email}</span>
                    <EndSessionButton>ออกจากระบบ</EndSessionButton>
                  </>
                }
              />
            }
          >
            <Route index element={<HomePage />} />
            <Route path="stage-controls" element={<StageControls />} />
            <Route path="brands" element={<BrandsPage />} />
            <Route path="brands/:id" element={<BrandPage />} />
            <Route path="setup" element={<Navigate to="/" replace />} />
            <Route path="*" element={<NotFoundPage />} />
          </Route>
        </Routes>
      )}
    </AccountGate>
  )
}
