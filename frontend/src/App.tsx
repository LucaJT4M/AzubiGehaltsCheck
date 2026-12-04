import { Route, Routes } from 'react-router'
import { ProtectedRoute } from './auth/ProtectedRoute'
import { Layout } from './components/Layout'
import { AccountPage } from './pages/AccountPage'
import { AdminPage } from './pages/AdminPage'
import { CheckPage } from './pages/CheckPage'
import { LoginPage } from './pages/LoginPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { RegisterPage } from './pages/RegisterPage'
import { StartPage } from './pages/StartPage'

export default function App() {
  return (
    <Routes>
      {/* Alle Seiten im gemeinsamen Layout; auf der Startseite liegt der Header über dem Foto */}
      <Route element={<Layout />}>
        <Route path="/" element={<StartPage />} />
        <Route path="/check" element={<CheckPage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />

        {/* Nur für angemeldete Nutzer */}
        <Route element={<ProtectedRoute />}>
          <Route path="/konto" element={<AccountPage />} />
        </Route>

        {/* Nur für Admins */}
        <Route element={<ProtectedRoute requiredRole="Admin" />}>
          <Route path="/admin" element={<AdminPage />} />
        </Route>

        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
