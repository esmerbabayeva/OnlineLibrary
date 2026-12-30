import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, refreshSession, setAccessToken, setSessionLostHandler, type AuthResponse, type User } from '../lib/api'
import { AuthContext } from './AuthContext'

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [user, setUser] = useState<User | null>(null)
  const [isLoading, setIsLoading] = useState(true)

  const endSession = useCallback(() => {
    setAccessToken(null)
    setUser(null)
    queryClient.clear()
  }, [queryClient])

  useEffect(() => {
    setSessionLostHandler(endSession)
    let active = true
    refreshSession()
      .then((session) => active && setUser(session?.user ?? null))
      .catch(() => active && setUser(null))
      .finally(() => active && setIsLoading(false))
    return () => {
      active = false
    }
  }, [endSession])

  const startSession = useCallback((session: AuthResponse) => {
    setAccessToken(session.accessToken)
    setUser(session.user)
    // Some answers differ for a guest, for example whose collection it is.
    void queryClient.resetQueries()
  }, [queryClient])

  const logout = useCallback(async () => {
    await api('/auth/logout', { method: 'POST' })
    endSession()
  }, [endSession])

  const value = useMemo(
    () => ({ user, isLoading, startSession, updateUser: setUser, logout }),
    [user, isLoading, startSession, logout],
  )
  return <AuthContext value={value}>{children}</AuthContext>
}
