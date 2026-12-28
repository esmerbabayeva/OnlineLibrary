import type { CSSProperties } from 'react'

const PASTEL_COUNT = 12

/** Picks one of the pastels defined in styles/tokens.css. A category uses its place in the category list. */
export const pastel = (index: number) => ({ '--pastel': `var(--pastel-${(index % PASTEL_COUNT) + 1})` }) as CSSProperties
