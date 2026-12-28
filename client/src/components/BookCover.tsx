import { imageUrl } from '../lib/api'

/** The title always stands next to the cover, so the picture itself stays silent for screen readers. */
export function BookCover({ coverKey }: { coverKey: string }) {
  return <span className="cover"><img src={imageUrl('covers', coverKey)} alt="" loading="lazy" decoding="async" /></span>
}
