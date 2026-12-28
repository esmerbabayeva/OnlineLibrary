import { imageUrl } from '../lib/api'
import { initials } from '../lib/format'

const COLORS = ['garnet', 'pine', 'slate', 'ink']

export function Portrait({ author, size }: { author: { fullName: string; photoKey: string | null }; size: number }) {
  const style = { width: size, fontSize: size * 0.32 }
  if (author.photoKey) return <img className="portrait" src={imageUrl('author-photos', author.photoKey)} alt="" loading="lazy" style={style} />
  const color = COLORS[[...author.fullName].reduce((sum, letter) => sum + letter.codePointAt(0)!, 0) % COLORS.length]
  return <span className={`portrait portrait-${color}`} style={style} aria-hidden>{initials(author.fullName)}</span>
}
