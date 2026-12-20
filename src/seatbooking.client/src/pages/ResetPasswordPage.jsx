import { useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { authApi, getErrorMessage } from '../api/client'
import { EmptyState, ErrorBox } from '../components/Status'

export default function ResetPasswordPage() {
  const [searchParams] = useSearchParams()
  const navigate = useNavigate()
  const token = searchParams.get('token')

  const [form, setForm] = useState({ password: '', confirmPassword: '' })
  const [showPassword, setShowPassword] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState('')
  const [linkExpired, setLinkExpired] = useState(false)

  if (!token) {
    return (
      <EmptyState icon="🔗" title="This reset link is incomplete">
        <p>Open the link from the email again, or ask for a new one.</p>
        <Link to="/forgot-password" className="btn">
          Get a new link
        </Link>
      </EmptyState>
    )
  }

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
      await authApi.resetPassword(token, form.password)
      navigate('/login', { replace: true, state: { notice: 'Password changed. Log in with your new password.' } })
    } catch (err) {
      setError(getErrorMessage(err))
      setLinkExpired(err.response?.status === 400)
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <h1>Choose a new password</h1>
      <p className="muted">Use at least 6 characters.</p>

      <form className="form-card" onSubmit={handleSubmit}>
        <ErrorBox message={error} />
        {linkExpired && (
          <p className="small center">
            <Link to="/forgot-password" className="text-link">
              Send me a new link
            </Link>
          </p>
        )}

        <label>
          New password
          <input
            name="password"
            type={showPassword ? 'text' : 'password'}
            value={form.password}
            onChange={handleChange}
            required
            minLength={6}
            autoFocus
          />
        </label>

        <label>
          Confirm new password
          <input
            name="confirmPassword"
            type={showPassword ? 'text' : 'password'}
            value={form.confirmPassword}
            onChange={handleChange}
            required
          />
        </label>

        <label className="checkbox-label">
          <input type="checkbox" checked={showPassword} onChange={(e) => setShowPassword(e.target.checked)} />
          Show passwords
        </label>

        <button className="btn btn-block" type="submit" disabled={submitting}>
          {submitting ? 'Saving...' : 'Save new password'}
        </button>
      </form>
    </div>
  )
}
