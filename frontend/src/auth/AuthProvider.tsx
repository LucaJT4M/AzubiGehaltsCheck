import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { AuthContext, AuthError, type AuthUser } from './AuthContext'

// Antwort von /api/auth/login und /api/auth/refresh
type TokenResponse = {
  accessToken: string
  accessTokenExpiresAt: string
  email: string
  roles: string[]
}

// Liest die Fehlermeldung aus ProblemDetails, sonst Standardtext
async function readErrorMessage(response: Response, fallback: string): Promise<string> {
  try {
    const problem = await response.json()
    return problem.detail ?? problem.title ?? fallback
  } catch {
    return fallback
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null)
  const [accessToken, setAccessToken] = useState<string | null>(null)
  const [expiresAt, setExpiresAt] = useState<number | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const restoreStarted = useRef(false)

  const applySession = useCallback((data: TokenResponse) => {
    setAccessToken(data.accessToken)
    setUser({ email: data.email, roles: data.roles })
    setExpiresAt(new Date(data.accessTokenExpiresAt).getTime())
  }, [])

  const clearSession = useCallback(() => {
    setAccessToken(null)
    setUser(null)
    setExpiresAt(null)
  }, [])

  // Neues Access Token holen – gibt es zurück (oder null, wenn die Sitzung abgelaufen ist)
const refresh = useCallback(async (): Promise<string | null> => {
  try {
    const response = await fetch('/api/auth/refresh', {
      method: 'POST',
      signal: AbortSignal.timeout(10_000), // nach 10 Sekunden abbrechen statt ewig warten
    })
    if (!response.ok) {
      clearSession()
      return null
    }
    const data: TokenResponse = await response.json()
    applySession(data)
    return data.accessToken
  } catch {
    // Server nicht erreichbar oder Zeitüberschreitung → als "nicht angemeldet" behandeln
    clearSession()
    return null
  }
}, [applySession, clearSession])

  // Beim Start einmal prüfen, ob noch eine Sitzung besteht (z. B. nach Neuladen der Seite)
  useEffect(() => {
    if (restoreStarted.current) return
    restoreStarted.current = true
    refresh().finally(() => setIsLoading(false))
  }, [refresh])

  // Access Token läuft nach 15 Minuten ab → 1 Minute vorher automatisch erneuern
  useEffect(() => {
    if (expiresAt === null) return
    const delay = Math.max(expiresAt - Date.now() - 60_000, 0)
    const timer = setTimeout(() => void refresh(), delay)
    return () => clearTimeout(timer)
  }, [expiresAt, refresh])

  const login = useCallback(async (email: string, password: string) => {
    const response = await fetch('/api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password }),
    })
    if (!response.ok) {
      throw new AuthError(response.status, await readErrorMessage(response, 'Anmeldung fehlgeschlagen.'))
    }
    applySession(await response.json())
  }, [applySession])

  const register = useCallback(async (email: string, password: string) => {
    const response = await fetch('/api/auth/register', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password }),
    })
    if (!response.ok) {
      throw new AuthError(response.status, await readErrorMessage(response, 'Registrierung fehlgeschlagen.'))
    }
    applySession(await response.json()) // Server gibt nach der Registrierung direkt Tokens zurück
  }, [applySession])

  const logout = useCallback(async () => {
    try {
      await fetch('/api/auth/logout', {
        method: 'POST',
        headers: accessToken ? { Authorization: `Bearer ${accessToken}` } : {},
      })
    } finally {
      clearSession() // lokal immer abmelden, auch wenn der Server nicht antwortet
    }
  }, [accessToken, clearSession])

  // fetch mit Access Token; bei 401 einmal Token erneuern und Anfrage wiederholen
const authFetch = useCallback(async (url: string, init: RequestInit = {}) => {
  const send = (token: string | null) =>
    fetch(url, {
      ...init,
      headers: {
        ...init.headers,
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
    })

  let response = await send(accessToken)
    if (response.status === 401) {
      const newToken = await refresh()
      if (newToken) {
        response = await send(newToken)
      }
    }
   return response
  }, [accessToken, refresh])

  const value = useMemo(
  () => ({ user, accessToken, isLoading, login, register, logout, authFetch }),
  [user, accessToken, isLoading, login, register, logout, authFetch],
)

  return <AuthContext value={value}>{children}</AuthContext>
}