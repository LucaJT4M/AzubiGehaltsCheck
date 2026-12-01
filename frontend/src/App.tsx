import { Route, Routes } from 'react-router'
import { Layout } from './components/Layout'
import { CheckPage } from './pages/CheckPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { StartPage } from './pages/StartPage'

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<StartPage />} />
      <Route element={<Layout />}>
        <Route path="/check" element={<CheckPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}