import { imageUrl } from '../lib/api'
import { initials } from '../lib/format'

interface Props { user: { fullName: string; avatarKey: string | null }; size?: number }

export function Avatar({ user, size = 36 }: Props) {
  const style = { width: size, height: size, fontSize: size * 0.4 }
  if (user.avatarKey) return <img className="avatar" src={imageUrl('avatars', user.avatarKey)} alt="" style={style} />
  return <span className="avatar" style={style} aria-hidden>{initials(user.fullName)}</span>
}
