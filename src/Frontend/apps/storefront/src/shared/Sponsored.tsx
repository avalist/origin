/** Stands on every place that a brand pays for. It takes the colour of the text around it. */
export const Sponsored = ({ className = '' }: { className?: string }) => (
  <span
    className={`inline-block rounded-pill border border-current px-3 text-[0.9375rem] leading-[1.75] font-normal whitespace-nowrap ${className}`}
  >
    สปอนเซอร์
  </span>
)
