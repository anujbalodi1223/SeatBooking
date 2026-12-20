import { useState } from 'react'
import { Link } from 'react-router-dom'
import { authApi, getErrorMessage } from '../api/client'
import { ErrorBox } from '../components/Status'

export default function ForgotPasswordPage() {
  const [email, setEmail] = useState('')
  const [sentTo, setSentTo] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState('')

  const handleSubmit = async (e) => {
    e.preventDefault()
    setSubmitting(true)
    setError('')
    try {
      await authApi.forgotPassword(email)
      setSentTo(email)
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setSubmitting(false)
    }
  }

  if (sentTo) {
    return (
      <div className="auth-page">
        <div className="form-card center">
          <div className="big-icon">📬</div>
          <h1>Check your email</h1>
          <p className="muted">
            If an account exists for <strong>{sentTo}</strong>, we've sent a link to reset your password. It
            expires in 30 minutes.
          </p>
          <p className="muted small">Nothing there? Check your spam folder, or try again in a minute.</p>
          <div className="button-row">
            <button type="button" className="btn btn-outline" onClick={() => setSentTo('')}>
              Use another email
            </button>
            <Link to="/login" className="btn">
              Back to log in
            </Link>
          </div>
        </div>
      </div>
    )
  }

  return (
    <div className="auth-page">
      <h1>Forgot your password?</h1>
      <p className="muted">Enter the email you signed up with and we'll send you a link to choose a new one.</p>

      <form className="form-card" onSubmit={handleSubmit}>
        <ErrorBox message={error} />

        <label>
          Email
          <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoFocus />
        </label>

        <button className="btn btn-block" type="submit" disabled={submitting}>
          {submitting ? 'Sending...' : 'Send reset link'}
        </button>

        <p className="muted small center">
          Remembered it?{' '}
          <Link to="/login" className="text-link">
            Log in
          </Link>
        </p>
      </form>
    </div>
  )
}
