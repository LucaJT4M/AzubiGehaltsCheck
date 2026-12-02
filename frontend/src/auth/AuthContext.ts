import { createContext } from 'react'

export type AuthUser = {
    email: string
    roles: string[]
}

export type AuthContextValue = {
    user: AuthUser | null
    accessToken: string | null     // nur im Speicher, nie in localStorage (XSS-Schutz)
    isLoading: boolean             // true, solange beim Start die Sitzung geprüft wird
    login: (email: string, password: string) => Promise<void>
    register: (email: string, password: string) => Promise<void>
    logout: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)