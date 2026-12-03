import { Route, Routes } from 'react-router'
import { Layout } from './components/Layout'
import { CheckPage } from './pages/CheckPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { StartPage } from './pages/StartPage'
import { RegisterPage } from './pages/RegisterPage'
import { LoginPage } from './pages/LoginPage'
import { ProtectedRoute } from './auth/ProtectedRoute'
import { AccountPage } from './pages/AccountPage'

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<StartPage />} />
      <Route element={<Layout />}>
      
        <Route element={<ProtectedRoute />}>
          <Route path="/konto" element={<AccountPage />} />
        </Route>

        <Route path="/register" element={<RegisterPage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/check" element={<CheckPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}