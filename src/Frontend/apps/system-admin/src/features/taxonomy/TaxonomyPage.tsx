import { LoadState } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import {
  Button,
  buttonVariants,
  ConfirmDialog,
  PageHeader,
  Select,
  Status,
  Table,
} from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Pencil, Plus, ScrollText } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router'
import {
  allowsAddition,
  categories,
  categoryName,
  fieldName,
  fieldsOf,
  taxonomyErrors,
  termState,
} from './labels'
import { taxonomyKey, termsQuery, type Term, type TermList } from './queries'
import { AddTerm, EditTerm } from './TermForms'

/**
 * The list is part of the path, so that the guard of an unsaved form also holds back a change to another list.
 */
export function TaxonomyPage() {
  const { category = '', field = '' } = useParams()
  const fields = fieldsOf(category)
  if (!fields.includes(field)) {
    const known = fields.length > 0 ? category : categories[0]
    return <Navigate to={`/taxonomy/${known}/${fieldsOf(known)[0]}`} replace />
  }
  return <Taxonomy category={category} field={field} />
}

function Taxonomy({ category, field }: TermList) {
  const navigate = useNavigate()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [notice, setNotice] = useState('')
  const fields = fieldsOf(category)
  const show = (nextCategory: string, nextField: string) =>
    void navigate(`/taxonomy/${nextCategory}/${nextField}`)

  return (
    <div className="space-y-4">
      <title>คำที่ใช้กับสินค้า | Coffee Collective</title>
      <PageHeader
        title="คำที่ใช้กับสินค้า"
        headingRef={heading}
        description="คำที่แบรนด์เลือกได้เมื่อกรอกข้อมูลสินค้า"
        notice={notice}
        actions={
          <Link
            to="/audit-records?type=taxonomy_term"
            className={buttonVariants({ variant: 'quiet' })}
          >
            <ScrollText />
            ดูบันทึกการแก้ไข
          </Link>
        }
      />
      <div className="flex flex-wrap gap-2">
        <Select
          aria-label="หมวดสินค้า"
          value={category}
          onChange={({ target }) => {
            const next = fieldsOf(target.value)
            show(target.value, next.includes(field) ? field : (next[0] ?? ''))
          }}
          className="max-sm:w-full"
        >
          {categories.map((code) => (
            <option key={code} value={code}>
              {categoryName(code)}
            </option>
          ))}
        </Select>
        <Select
          aria-label="รายการคำ"
          value={field}
          onChange={({ target }) => show(category, target.value)}
          className="max-sm:w-full"
        >
          {fields.map((code) => (
            <option key={code} value={code}>
              {fieldName(code)}
            </option>
          ))}
        </Select>
      </div>
      <Terms
        key={`${category}/${field}`}
        category={category}
        field={field}
        onNotice={setNotice}
        focusTop={() => heading.current?.focus()}
      />
    </div>
  )
}

function Terms({
  onNotice,
  focusTop,
  ...list
}: TermList & { onNotice: (message: string) => void; focusTop: () => void }) {
  const terms = useQuery(termsQuery(list))
  // What was read before must not stay on the screen of someone who may no longer read it.
  const isDenied =
    terms.error instanceof ProblemDetailsError && terms.error.code === 'permission_denied'
  const data = isDenied ? undefined : terms.data
  const client = useQueryClient()
  useEffect(() => {
    if (isDenied) client.removeQueries({ queryKey: taxonomyKey, type: 'inactive' })
  }, [client, isDenied])
  /** The id of the term that is being changed, or `new`. */
  const form = useOpenForm<string>(focusTop)
  const { editing } = form
  const edited = data?.find(({ id }) => id === editing)
  const canAdd = allowsAddition(list.field)

  // Keeps focus in the list's control, unless what had it is gone, such as the question about an unsaved form.
  const top = useRef(focusTop)
  useEffect(() => {
    if (document.activeElement === document.body) top.current()
  }, [])

  const open = (next?: string) => {
    if (next) onNotice('')
    form.open(next)
  }
  const formProps = {
    list,
    onUnsaved: form.setIsUnsaved,
    onSaved: (message: string) => {
      onNotice(message)
      form.close()
    },
    onCancel: () => open(),
  }
  const isOpen = !!data && (editing === 'new' || !!edited)

  return (
    <>
      <LoadState query={{ ...terms, data }} loading="กำลังโหลดคำ" texts={taxonomyErrors} />
      {data && (
        <div
          className={
            isOpen ? 'grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]' : undefined
          }
        >
          {editing === 'new' && <AddTerm {...formProps} />}
          {edited && <EditTerm key={edited.id} term={edited} {...formProps} />}
          <div className="min-w-0 space-y-3 xl:order-first">
            {canAdd ? (
              editing !== 'new' && (
                <Button onClick={() => open('new')}>
                  <Plus />
                  เพิ่มคำ
                </Button>
              )
            ) : (
              <p className="text-muted-foreground">รายการนี้มีคำตายตัว เพิ่มคำใหม่ไม่ได้ แต่แก้ชื่อหรือเลิกใช้ได้</p>
            )}
            <TermsTable list={list} terms={data} onEdit={open} />
          </div>
        </div>
      )}
      <ConfirmDialog {...form.discard}>
        <p>สิ่งที่กรอกในแบบฟอร์มจะหายไป</p>
      </ConfirmDialog>
    </>
  )
}

function TermsTable({
  list,
  terms,
  onEdit,
}: {
  list: TermList
  terms: Term[]
  onEdit: (id: string) => void
}) {
  // The terms in use come first. Each part keeps the order of the server.
  const sorted = [...terms].sort((a, b) => Number(a.retired) - Number(b.retired))
  return (
    <div className="overflow-clip rounded-plate border">
      {sorted.length === 0 ? (
        <p className="p-4">ยังไม่มีคำในรายการนี้</p>
      ) : (
        <Table
          label={`${fieldName(list.field)}ของ${categoryName(list.category)}`}
          columns={['ชื่อที่แสดง', 'รหัส', 'สถานะ', '']}
        >
          <Table.Body>
            {sorted.map((term) => {
              const state = termState(term.retired)
              return (
                <Table.Row key={term.id}>
                  <Table.Head>
                    <span className="wrap-anywhere">{term.label}</span>
                    {term.requiresGrind && (
                      <span className="block text-sm font-normal text-muted-foreground">
                        ต้องระบุระดับการบด
                      </span>
                    )}
                  </Table.Head>
                  <Table.Cell className="wrap-anywhere text-muted-foreground">
                    {term.code}
                  </Table.Cell>
                  <Table.Cell>
                    <Status tone={state.tone}>{state.name}</Status>
                  </Table.Cell>
                  <Table.Cell>
                    <div className="flex md:justify-end">
                      <Button
                        variant="quiet"
                        size="small"
                        aria-label={`แก้ไข – ${term.label}`}
                        onClick={() => onEdit(term.id)}
                      >
                        <Pencil />
                        แก้ไข
                      </Button>
                    </div>
                  </Table.Cell>
                </Table.Row>
              )
            })}
          </Table.Body>
        </Table>
      )}
    </div>
  )
}
