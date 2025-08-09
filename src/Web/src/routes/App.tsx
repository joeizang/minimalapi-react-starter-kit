import { Link, Outlet, Route, Routes } from 'react-router-dom'
import { LoginPage } from '../features/auth/LoginPage'
import { RegisterPage } from '../features/auth/RegisterPage'
import { TodosPage } from '../features/todos/TodosPage'
import { AuthProvider, useAuth } from '../features/auth/auth'

function Protected({ children }: { children: React.ReactNode }) {
  const { isAuthed } = useAuth()
  if (!isAuthed) return <LoginPage />
  return <>{children}</>
}

export default function App() {
  return (
    <AuthProvider>
      <div className="min-h-screen">
        <nav className="border-b bg-white">
          <div className="mx-auto max-w-5xl px-4 py-3 flex items-center gap-4">
            <Link to="/" className="font-semibold">Starter</Link>
            <div className="ml-auto flex gap-3">
              <Link to="/todos" className="text-sm">Todos</Link>
              <Link to="/login" className="text-sm">Login</Link>
              <Link to="/register" className="text-sm">Register</Link>
            </div>
          </div>
        </nav>
        <div className="mx-auto max-w-5xl px-4 py-6">
          <Routes>
            <Route path="/" element={<div>Welcome</div>} />
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/todos" element={<Protected><TodosPage /></Protected>} />
            <Route path="*" element={<div>Not Found</div>} />
          </Routes>
          <Outlet />
        </div>
      </div>
    </AuthProvider>
  )
}
