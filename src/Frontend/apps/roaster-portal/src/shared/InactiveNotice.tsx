import { ErrorAlert } from '@origin/account'
import { Button, ConfirmDialog, Notice, Status } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { Link } from 'react-router'
import { accessKey, useAccess } from './access'
import { api } from './api'

/**
 * Says that all products are hidden because nobody from the brand signed in for a long time, and lets those who manage
 * products bring them back. Shows nothing for an active brand.
 */
export function InactiveNotice({ also }: { also?: string }) {
  const client = useQueryClient()
  const { brand, rights = [] } = useAccess().data ?? {}
  const done = useRef<HTMLParagraphElement>(null)
  const [isAsking, setIsAsking] = useState(false)
  const confirm = useMutation({
    mutationFn: () => api.post('/api/v1/brand/activity/confirm'),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: accessKey })
      setIsAsking(false)
      // What other pages and parts read before was without the products.
      void client.invalidateQueries()
    },
    // The right may have ended, or the change was applied although no answer arrived.
    onError: () => client.invalidateQueries({ queryKey: accessKey }),
  })
  const isInactive = !!brand?.isInactive
  if (!isInactive && !isAsking && !confirm.isSuccess) return null

  return (
    <div className="space-y-2">
      {isInactive ? (
        <>
          <p>
            <Status tone="wait">สินค้าถูกซ่อน</Status> ไม่มีใครจากแบรนด์เข้าสู่ระบบเป็นเวลานาน
            สินค้าทั้งหมดจึงไม่แสดง {also}
          </p>
          {rights.includes('products.manage') ? (
            <Button
              variant="quiet"
              onClick={() => {
                confirm.reset()
                setIsAsking(true)
              }}
            >
              ข้อมูลยังเป็นปัจจุบัน แสดงสินค้าอีกครั้ง
            </Button>
          ) : (
            <p>ให้เจ้าของแบรนด์หรือทีมงานที่มีสิทธิ์สินค้า ยืนยันว่าข้อมูลยังเป็นปัจจุบัน สินค้าจึงจะกลับมาแสดง</p>
          )}
        </>
      ) : (
        confirm.isSuccess && <Notice textRef={done}>ยืนยันแล้ว สินค้าที่เผยแพร่อยู่กลับมาแสดงแล้ว</Notice>
      )}
      <ConfirmDialog
        open={isAsking}
        title="ข้อมูลสินค้ายังเป็นปัจจุบันใช่ไหม"
        action="ยืนยันและแสดงสินค้า"
        cancel="กลับ"
        loading={confirm.isPending}
        onCancel={() => setIsAsking(false)}
        onConfirm={() => confirm.mutate()}
        onClosed={() => done.current?.focus()}
      >
        <p>
          ตรวจราคา สถานะขาย และรายละเอียดของสินค้าที่เผยแพร่อยู่ก่อน{' '}
          <Link
            to="/products"
            className="underline underline-offset-4"
            onClick={() => setIsAsking(false)}
          >
            ดูรายการสินค้า
          </Link>
        </p>
        <p>
          เมื่อยืนยัน สินค้าที่เผยแพร่อยู่ทั้งหมดจะกลับมาแสดงทันที ส่วนสินค้าที่รอตรวจสอบ เลิกเผยแพร่ หรือผู้ดูแลระบบซ่อน
          จะยังไม่แสดง
        </p>
        <ErrorAlert error={confirm.error} />
      </ConfirmDialog>
    </div>
  )
}
