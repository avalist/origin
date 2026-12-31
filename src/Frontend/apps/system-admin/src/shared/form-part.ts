import type { ComponentType, RefObject } from 'react'
import type { FormProps } from './ReviewForm'

/** What a page gives to a part of another feature that has forms, so that the page keeps one form open at a time. */
export interface FormPartProps {
  headingRef: RefObject<HTMLHeadingElement | null>
  /** Which form of the part is open, in the part's own words. */
  editing: string | undefined
  onOpen: (form: string) => void
  formProps: FormProps
}

/** The actions of operators about a brand, or about one of its products only. */
export type EnforcementPart = ComponentType<FormPartProps & { productId?: string }>
