import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { api, ApiError, getToken, setToken, type CurrentUser } from './api'
import { resetConnection } from './tutorStream'

type AuthState = {
  user: CurrentUser | null

  loading: boolean
  signIn: (email: string, password: string) => Promise<void>
  signUp: (email: string, password: string) => Promise<void>
  signOut: () => void
  refresh: () => Promise<void>
}

const AuthContext = createContext<AuthState | null>(null)

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [loading, setLoading] = useState(true)

  const refresh = useCallback(async () => {
    if (!getToken()) {
      setUser(null)
      setLoading(false)
      return
    }

    try {
      setUser(await api.me())
    } catch (error) {
      if (error instanceof ApiError && error.isUnauthenticated) setToken(null)
      setUser(null)
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    void refresh()
  }, [refresh])

  useEffect(() => {
    const onStorage = (event: StorageEvent) => {
      if (event.key === 'codemply.token') void refresh()
    }

    window.addEventListener('storage', onStorage)
    return () => window.removeEventListener('storage', onStorage)
  }, [refresh])

  const authenticate = useCallback(
    async (fn: () => Promise<{ accessToken: string }>) => {
      const { accessToken } = await fn()
      setToken(accessToken)
      await refresh()
    },
    [refresh],
  )

  const value = useMemo<AuthState>(
    () => ({
      user,
      loading,
      signIn: (email, password) => authenticate(() => api.login(email, password)),
      signUp: (email, password) => authenticate(() => api.register(email, password)),
      signOut: () => {
        void resetConnection()
        setToken(null)
        setUser(null)
      },
      refresh,
    }),
    [user, loading, authenticate, refresh],
  )

  return <AuthContext value={value}>{children}</AuthContext>
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside AuthProvider')
  return context
}
