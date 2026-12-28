import { imageUrl } from '../lib/api'
import { pastel } from '../lib/colors'
import { initials } from '../lib/format'

export function Portrait({ author, size }: { author: { fullName: string; photoKey: string | null }; size: number }) {
  const style = { width: size, fontSize: size * 0.32 }
  if (author.photoKey) return <img className="portrait" src={imageUrl('author-photos', author.photoKey)} alt="" loading="lazy" style={style} />
  const color = pastel([...author.fullName].reduce((sum, letter) => sum + letter.codePointAt(0)!, 0))
  return <span className="portrait" style={{ ...style, ...color }} aria-hidden>{initials(author.fullName)}</span>
}
