import { cva } from 'class-variance-authority'

/** Kept apart from Button so that links and server components can use the same look. */
export const buttonVariants = cva(
  'inline-flex items-center justify-center gap-2 rounded-(--control-radius) font-medium transition-colors disabled:cursor-not-allowed disabled:opacity-60 aria-disabled:cursor-progress aria-disabled:opacity-60 [&_svg]:size-4 [&_svg]:shrink-0',
  {
    variants: {
      variant: {
        primary: 'bg-primary text-primary-foreground hover:bg-primary/90',
        quiet: 'border border-(--control-line) text-foreground hover:bg-foreground/5',
      },
      size: {
        default: 'min-h-(--control-height) px-(--control-inset) py-(--control-pad)',
        /** For the rows of a table. */
        small: 'min-h-8 whitespace-nowrap px-3 py-0.5 text-sm pointer-coarse:min-h-11',
      },
    },
    defaultVariants: { variant: 'primary', size: 'default' },
  },
)
