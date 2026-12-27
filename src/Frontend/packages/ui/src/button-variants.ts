import { cva } from 'class-variance-authority'

/** Kept apart from Button so that links and server components can use the same look. */
export const buttonVariants = cva(
  'inline-flex min-h-12 items-center justify-center gap-2 rounded-pill px-[1.6rem] py-[0.6rem] font-medium transition-colors disabled:cursor-not-allowed disabled:opacity-60 aria-disabled:cursor-progress aria-disabled:opacity-60',
  {
    variants: {
      variant: {
        primary: 'bg-primary text-primary-foreground hover:bg-primary/90',
        quiet: 'border border-foreground text-foreground hover:bg-foreground/5',
      },
    },
    defaultVariants: { variant: 'primary' },
  },
)
