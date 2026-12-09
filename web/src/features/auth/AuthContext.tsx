import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { refreshSession } from '../../api/client'
import { authApi } from '../../api/endpoints'
import { tokenStore } from '../../api/tokenStore'
import type { LoginRequest, RegisterRequest, User } from '../../types/api'

interface AuthState {
  user: User | null
  isAdmin: boolean
  /** True until the stored refresh token (if any) has been exchanged on start-up. */
  isRestoring: boolean
  login: (request: LoginRequest) => Promise<User>
  register: (request: RegisterRequest) => Promise<User>
  logout: () => void
}

const AuthContext = createContext<AuthState | null>(null)

/** The only global client state: who is signed in. Everything else is server state in TanStack Query. */
export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [user, setUser] = useState<User | null>(tokenStore.getUser())
  const [isRestoring, setIsRestoring] = useState(() => tokenStore.getRefreshToken() !== null && tokenStore.getUser() === null)

  useEffect(() => tokenStore.subscribe(setUser), [])

  useEffect(() => {
    if (!isRestoring) return
    refreshSession().finally(() => setIsRestoring(false))
  }, [isRestoring])

  const login = useCallback(async (request: LoginRequest) => {
    const auth = await authApi.login(request)
    tokenStore.setSession(auth)
    return auth.user
  }, [])

  const register = useCallback(async (request: RegisterRequest) => {
    const auth = await authApi.register(request)
    tokenStore.setSession(auth)
    return auth.user
  }, [])

  const logout = useCallback(() => {
    tokenStore.clear()
    queryClient.clear()
  }, [queryClient])

  const value = useMemo<AuthState>(
    () => ({ user, isAdmin: user?.roles.includes('Admin') ?? false, isRestoring, login, register, logout }),
    [user, isRestoring, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth(): AuthState {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>')
  return context
}
