import { zodResolver } from '@hookform/resolvers/zod'
import { ProblemDetailsError, type ApiProblem } from '@origin/api-client'
import { Alert, Button, Field, Input } from '@origin/ui'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useForm } from 'react-hook-form'
import { expect, test, vi } from 'vitest'
import { z } from 'zod'

/** The pattern for real forms: Zod checks first, then server field errors are shown on the same inputs. */
const schema = z.object({
  name: z.string().trim().min(1, 'กรุณากรอกชื่อ'),
  slug: z.string().regex(/^[a-z-]+$/, 'ใช้ตัวอักษร a-z และขีดเท่านั้น'),
})
type Values = z.infer<typeof schema>
const isField = (path: string): path is keyof Values => path in schema.shape

function ExampleForm({ save }: { save: (values: Values) => Promise<void> }) {
  const { register, handleSubmit, setError, formState } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { name: '', slug: '' },
  })
  const { errors, isSubmitting } = formState

  const submit = handleSubmit(async (values) => {
    try {
      await save(values)
    } catch (error) {
      const fieldErrors = error instanceof ProblemDetailsError ? error.fieldErrors : {}
      const known = Object.entries(fieldErrors).filter(([path]) => isField(path))
      known.forEach(([path, [first]], index) =>
        setError(path as keyof Values, { message: first?.message }, { shouldFocus: index === 0 }),
      )
      // Anything that no input can show still has to reach the user.
      if (known.length === 0 || known.length < Object.keys(fieldErrors).length) {
        setError('root', { message: 'บันทึกไม่สำเร็จ ลองอีกครั้ง' })
      }
    }
  })

  return (
    <form noValidate onSubmit={(event) => void submit(event)}>
      {errors.root && <Alert>{errors.root.message}</Alert>}
      <Field label="ชื่อ" error={errors.name?.message}>
        {(control) => <Input {...control} {...register('name')} />}
      </Field>
      <Field label="ที่อยู่ร้าน" error={errors.slug?.message}>
        {(control) => <Input {...control} {...register('slug')} />}
      </Field>
      <Button type="submit" loading={isSubmitting}>
        บันทึก
      </Button>
    </form>
  )
}

const rejection = (errors?: ApiProblem['errors']) =>
  new ProblemDetailsError({
    type: 'about:blank',
    title: 'Error',
    status: 400,
    code: 'validation',
    traceId: 'trace-1',
    errors,
  })

async function submitValid(save: (values: Values) => Promise<void>) {
  const user = userEvent.setup()
  render(<ExampleForm save={save} />)
  await user.type(screen.getByRole('textbox', { name: 'ชื่อ' }), 'ร้านตัวอย่าง')
  await user.type(screen.getByRole('textbox', { name: 'ที่อยู่ร้าน' }), 'example{Enter}')
}

test('invalid input is explained on its field and not sent', async () => {
  const user = userEvent.setup()
  const save = vi.fn()
  render(<ExampleForm save={save} />)
  await user.click(screen.getByRole('button', { name: 'บันทึก' }))

  const name = screen.getByRole('textbox', { name: 'ชื่อ' })
  expect(name).toBeInvalid()
  expect(name).toHaveAccessibleDescription(/กรุณากรอกชื่อ/)
  expect(name).toHaveFocus()
  expect(save).not.toHaveBeenCalled()
})

test('a server field error is linked to its input and focused', async () => {
  const save = vi
    .fn()
    .mockRejectedValue(rejection({ slug: [{ code: 'slug_taken', message: 'ที่อยู่นี้ถูกใช้แล้ว' }] }))
  await submitValid(save)

  const slug = screen.getByRole('textbox', { name: 'ที่อยู่ร้าน' })
  expect(save).toHaveBeenCalledExactlyOnceWith({ name: 'ร้านตัวอย่าง', slug: 'example' })
  expect(slug).toBeInvalid()
  expect(slug).toHaveAccessibleDescription(/ที่อยู่นี้ถูกใช้แล้ว/)
  expect(slug).toHaveFocus()
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
})

test.each([
  ['an unknown field', rejection({ other: [{ code: 'x', message: 'x' }] })],
  ['no field', rejection()],
])('a server error for %s is shown for the whole form', async (_, error) => {
  await submitValid(vi.fn().mockRejectedValue(error))
  expect(screen.getByRole('alert')).toHaveTextContent('บันทึกไม่สำเร็จ')
})
