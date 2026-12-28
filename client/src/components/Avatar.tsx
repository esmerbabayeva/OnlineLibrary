import { avatarUrl } from '../lib/api'

interface Props { user: { fullName: string; avatarKey: string | null }; size?: number }

export function Avatar({ user, size = 36 }: Props) {
  const style = { width: size, height: size, fontSize: size * 0.4 }
  if (user.avatarKey) return <img className="avatar" src={avatarUrl(user.avatarKey)} alt="" style={style} />
  return <span className="avatar" style={style} aria-hidden>{initials(user.fullName)}</span>
}

function initials(name: string) {
  const words = name.trim().split(/\s+/)
  const letters = [words[0], words.length > 1 ? words[words.length - 1] : ''].map((word) => [...word][0] ?? '')
  return letters.join('').toLocaleUpperCase('az')
}
