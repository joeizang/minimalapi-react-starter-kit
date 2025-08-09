import { FormEvent, useState } from 'react'
import { useAuth } from './auth'
import { Link } from 'react-router-dom'

export function RegisterPage() {
  const { register } = useAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setError(null)
    try {
      await register(email, password)
    } catch (err: any) {
      setError(err.message ?? 'Register failed')
    }
  }

  return (
    <div className="max-w-sm mx-auto">
      <h1 className="text-xl font-semibold mb-4">Register</h1>
      {error && <p className="text-red-600 text-sm mb-2">{error}</p>}
      <form onSubmit={onSubmit} className="space-y-3">
        <input className="w-full rounded border px-3 py-2" placeholder="Email" value={email} onChange={e => setEmail(e.target.value)} />
        <input className="w-full rounded border px-3 py-2" placeholder="Password" type="password" value={password} onChange={e => setPassword(e.target.value)} />
        <button className="w-full rounded bg-black text-white px-3 py-2">Create account</button>
      </form>
      <p className="text-sm mt-3">Have an account? <Link className="underline" to="/login">Sign in</Link></p>
    </div>
  )
}
