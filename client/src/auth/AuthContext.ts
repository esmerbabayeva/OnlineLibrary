import { createContext, use } from 'react'
import type { AuthResponse, User } from '../lib/api'

export interface AuthState {
  user: User | null
  isLoading: boolean
  startSession: (session: AuthResponse) => void
  updateUser: (user: User) => void
  logout: () => Promise<void>
}

export const AuthContext = createContext<AuthState | null>(null)

export function useAuth(): AuthState {
  const context = use(AuthContext)
  if (!context) throw new Error('useAuth must be used inside AuthProvider')
  return context
}

export function useCurrentUser(): User {
  const { user } = useAuth()
  if (!user) throw new Error('useCurrentUser must be used behind RequireAuth')
  return user
}
