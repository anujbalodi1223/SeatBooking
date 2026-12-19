import { useEffect, useRef, useState } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../api/client'
import { useAuth } from '../context/AuthContext'
import { useToast } from '../context/ToastContext'
import { ErrorBox } from '../components/Status'

export default function LoginPage() {
  const { login, isLoggedIn } = useAuth()
  const { showToast } = useToast()
  const navigate = useNavigate()
  const location = useLocation()
  const emailRef = useRef(null)

  const [form, setForm] = useState({ email: '', password: '' })
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState('')

  const from = location.state?.from || '/'

  useEffect(() => {
    emailRef.current?.focus()
  }, [])

  if (isLoggedIn) return <Navigate to={from} replace />

  const handleChange = (e) => setForm({ ...form, [e.target.name]: e.target.value })

  const handleSubmit = async (e) => {
    e.preventDefault()
    setSubmitting(true)
    setError('')
    try {
      await login(form)
      showToast('Welcome back!')
      navigate(from, { replace: true })
    } catch (err) {
      setError(getErrorMessage(err))
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <h1>Log in</h1>
      <p className="muted">Log in to book seats and see your tickets.</p>

      <form className="form-card" onSubmit={handleSubmit}>
        <ErrorBox message={error} />

        <label>
          Email
          <input ref={emailRef} name="email" type="email" value={form.email} onChange={handleChange} required />
        </label>

        <label>
          Password
          <input name="password" type="password" value={form.password} onChange={handleChange} required />
        </label>

        <button className="btn btn-block" type="submit" disabled={submitting}>
          {submitting ? 'Logging in...' : 'Log in'}
        </button>

        <p className="muted small center">
          New here?{' '}
          <Link to="/register" state={location.state} className="text-link">
            Create an account
          </Link>
        </p>

        {import.meta.env.DEV && (
          <p className="dev-hint">Dev admin: admin@seatbooking.dev / Admin@123</p>
        )}
      </form>
    </div>
  )
}
