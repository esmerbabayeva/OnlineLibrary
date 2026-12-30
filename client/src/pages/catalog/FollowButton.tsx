import { useMutation, useQuery } from '@tanstack/react-query'
import { BellOff, BellPlus } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useAuth } from '../../auth/AuthContext'
import { useToast } from '../../components/toast'
import { Button } from '../../components/ui'
import { translateError } from '../../i18n'
import { api, errorCode } from '../../lib/api'
import { CATALOG, useCatalogRefresh, type Author } from '../../lib/catalog'
import { useSignedIn } from '../../lib/reader'

export function FollowButton({ author }: { author: Author }) {
  const { t } = useTranslation()
  const { user, isLoading } = useAuth()
  const signedIn = useSignedIn()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const path = `/me/authors/${author.id}/follow`
  const follow = useQuery({ queryKey: [CATALOG, path], queryFn: ({ signal }) => api<{ isFollowing: boolean }>(path, { signal }), enabled: !!user })
  const isFollowing = !!user && !!follow.data?.isFollowing

  const change = useMutation({
    mutationFn: (follows: boolean) => api(path, { method: follows ? 'PUT' : 'DELETE' }),
    onSuccess: async (_, follows) => {
      await refresh()
      toast(t(follows ? 'authors.followed' : 'authors.unfollowed', { name: author.fullName }))
    },
    onError: (error) => toast(translateError(errorCode(error)), 'error'),
  })

  const Icon = isFollowing ? BellOff : BellPlus
  return (
    <Button variant={isFollowing ? 'secondary' : 'primary'} pending={change.isPending} disabled={isLoading || follow.isLoading}
      onClick={signedIn(() => change.mutate(!isFollowing))}>
      {!change.isPending && <Icon size={18} aria-hidden />}{t(isFollowing ? 'authors.unfollow' : 'authors.follow')}
    </Button>
  )
}
