import { createContext, useContext, useEffect, useState } from 'react'
import { api } from '../../lib/api'

type User = { id: string; email: string }
type AuthContextType = {
  user: User | null
  isAuthed: boolean
  login: (email: string, password: string) => Promise<void>
  register: (email: string, password: string) => Promise<void>
  logout: () => Promise<void>
}

const AuthContext = createContext<AuthContextType>(null as any)

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null)

  useEffect(() => {
    api<User>('/api/v1/auth/me').then(setUser).catch(() => {})
  }, [])

  async function login(email: string, password: string) {
    await api('/api/v1/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) })
    const me = await api<User>('/api/v1/auth/me')
    setUser(me)
  }

  async function register(email: string, password: string) {
    await api('/api/v1/auth/register', { method: 'POST', body: JSON.stringify({ email, password }) })
    await login(email, password)
  }

  async function logout() {
    await api('/api/v1/auth/logout', { method: 'POST' })
    setUser(null)
  }

  return <AuthContext.Provider value={{ user, isAuthed: !!user, login, register, logout }}>{children}</AuthContext.Provider>
}

export function useAuth() { return useContext(AuthContext) }
