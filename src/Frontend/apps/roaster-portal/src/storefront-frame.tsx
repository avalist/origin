import { Storefront } from '@origin/storefront-view'
import { createRoot } from 'react-dom/client'
import { api } from './shared/api'
import './storefront-frame.css'

// A page of its own, so that the storefront gets its own styles and screen width instead of those of the portal.
const element = document.getElementById('root')!
const root = createRoot(element)

// The browser can bring this page back from memory after the person has signed out.
window.addEventListener('pageshow', ({ persisted }) => {
  if (!persisted) return
  element.hidden = true
  window.location.reload()
})

const images = '/api/v1/brand/storefront'

root.render(<p className="p-6">กำลังโหลดหน้าร้าน</p>)
api.get('/api/v1/brand/storefront/preview').then(
  (view) =>
    root.render(
      <Storefront
        view={view}
        imageUrl={(id) => `${images}/images/${id}`}
        coverUrl={(id) => `${images}/products/${id}/cover`}
      />,
    ),
  () =>
    root.render(
      <div role="alert" className="space-y-3 p-6">
        <p>เปิดหน้าร้านไม่ได้</p>
        <button
          type="button"
          className="underline underline-offset-4"
          onClick={() => window.location.reload()}
        >
          ลองอีกครั้ง
        </button>
      </div>,
    ),
)
