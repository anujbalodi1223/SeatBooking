import { useMemo } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import { formatPrice } from '../utils'

export default function BookingSummary({ selectedSeats, categories, categoryIndex, submitting, onSubmit, onClear }) {
  const { user, isLoggedIn } = useAuth()
  const location = useLocation()

  const lines = useMemo(
    () =>
      categories
        .map((c) => ({ ...c, seats: selectedSeats.filter((s) => s.categoryId === c.id) }))
        .filter((line) => line.seats.length > 0),
    [categories, selectedSeats],
  )

  const count = selectedSeats.length
  const total = lines.reduce((sum, line) => sum + line.price * line.seats.length, 0)

  const handleSubmit = (e) => {
    e.preventDefault()
    onSubmit()
  }

  return (
    <form className="summary-card" onSubmit={handleSubmit}>
      <h3>Booking summary</h3>

      {count === 0 ? (
        <p className="muted">Pick your seats on the map.</p>
      ) : (
        <>
          <div className="chips">
            {selectedSeats.map((s) => (
              <span key={s.id} className={`chip cat-${categoryIndex[s.categoryId]}`}>
                {s.label}
              </span>
            ))}
          </div>
          <button type="button" className="link-btn" onClick={onClear}>
            Clear selection
          </button>
        </>
      )}

      {lines.map((line) => (
        <div key={line.id} className="summary-line small-line">
          <span>
            {line.seats.length} x {line.name} ({formatPrice(line.price)})
          </span>
          <span>{formatPrice(line.price * line.seats.length)}</span>
        </div>
      ))}

      <div className="summary-line">
        <span>Total</span>
        <strong>{formatPrice(total)}</strong>
      </div>

      {isLoggedIn ? (
        <>
          <div className="booking-as">
            <span className="muted small">Booking as</span>
            <strong>{user.name}</strong>
            <span className="muted small">{user.email}</span>
          </div>

          <button className="btn btn-block" type="submit" disabled={count === 0 || submitting}>
            {submitting ? 'Holding seats...' : count === 0 ? 'Select seats' : 'Continue to payment'}
          </button>
          {count > 0 && <p className="muted small center hold-note">Seats are held for you for 10 minutes.</p>}
        </>
      ) : (
        <>
          <p className="muted small">You need an account to book seats.</p>
          <Link to="/login" state={{ from: location.pathname }} className="btn btn-block center">
            Log in to book
          </Link>
          <Link to="/register" state={{ from: location.pathname }} className="btn btn-outline btn-block center">
            Sign up
          </Link>
        </>
      )}
    </form>
  )
}
