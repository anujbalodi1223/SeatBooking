import { useState } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../api/client'
import { useAuth } from '../context/AuthContext'
import { useToast } from '../context/ToastContext'
import { ErrorBox } from '../components/Status'
import { pageAfterLogin } from '../utils'

export default function RegisterPage() {
  const { register, isLoggedIn } = useAuth()
  const { showToast } = useToast()
  const navigate = useNavigate()
  const location = useLocation()

  const [form, setForm] = useState({ name: '', email: '', password: '', confirmPassword: '' })
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState('')

  const from = pageAfterLogin(location.state?.from)

  if (isLoggedIn) return <Navigate to={from} replace />

  const handleChange = (e) => setForm({ ...form, [e.target.name]: e.target.value })

  const handleSubmit = async (e) => {
    e.preventDefault()

    if (form.password !== form.confirmPassword) {
      setError('Passwords do not match.')
      return
    }

    setSubmitting(true)
    setError('')
    try {
      const { name, email, password } = form
      await register({ name, email, password })
      showToast('Account created. You are logged in.')
      navigate(from, { replace: true })
    } catch (err) {
      setError(getErrorMessage(err))
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <h1>Create an account</h1>
      <p className="muted">Your bookings are saved to your account.</p>

      <form className="form-card" onSubmit={handleSubmit}>
        <ErrorBox message={error} />

        <label>
          Full name
          <input name="name" value={form.name} onChange={handleChange} required maxLength={100} />
        </label>

        <label>
          Email
          <input name="email" type="email" value={form.email} onChange={handleChange} required maxLength={150} />
        </label>

        <div className="form-row two">
          <label>
            Password
            <input
              name="password"
              type="password"
              value={form.password}
              onChange={handleChange}
              required
              minLength={6}
            />
          </label>
          <label>
            Confirm password
            <input
              name="confirmPassword"
              type="password"
              value={form.confirmPassword}
              onChange={handleChange}
              required
            />
          </label>
        </div>

        <button className="btn btn-block" type="submit" disabled={submitting}>
          {submitting ? 'Creating account...' : 'Sign up'}
        </button>

        <p className="muted small center">
          Already have an account?{' '}
          <Link to="/login" state={location.state} className="text-link">
            Log in
          </Link>
        </p>
      </form>
    </div>
  )
}
