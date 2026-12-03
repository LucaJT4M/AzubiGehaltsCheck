import { createContext } from 'react'

export type AuthUser = {
    email: string
    roles: string[]
}

export type AuthContextValue = {
    user: AuthUser | null
    accessToken: string | null     // nur im Speicher, nie in localStorage (XSS-Schutz)
    isLoading: boolean
    authFetch: (url: string, init?: RequestInit) => Promise<Response>             // true, solange beim Start die Sitzung geprüft wird
    login: (email: string, password: string) => Promise<void>
    register: (email: string, password: string) => Promise<void>
    logout: () => Promise<void>
}

// Fehler mit HTTP-Statuscode, damit die Seiten passende deutsche Texte zeigen können
export class AuthError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'AuthError'
    this.status = status
  }
}

export const AuthContext = createContext<AuthContextValue | null>(null)