import { useMemo, useState, useTransition } from 'react'
import { Link } from 'react-router-dom'
import { bookingsApi } from '../api/client'
import useFetch from '../hooks/useFetch'
import useCountdown from '../hooks/useCountdown'
import { useAuth } from '../context/AuthContext'
import EventImage from '../components/EventImage'
import { EmptyState, ErrorBox, Spinner } from '../components/Status'
import { formatCountdown, formatDateTime, formatPrice } from '../utils'

const TABS = [
  { key: 'upcoming', label: 'Upcoming' },
  { key: 'past', label: 'Past' },
  { key: 'cancelled', label: 'Cancelled' },
]

function HoldBadge({ expiresAt }) {
  const secondsLeft = useCountdown(expiresAt)
  return <span className="pill pill-amber">Pay within {formatCountdown(secondsLeft)}</span>
}

function tabOf(booking) {
  if (booking.status === 'Cancelled') return 'cancelled'
  return new Date(booking.eventStartsAt) > new Date() ? 'upcoming' : 'past'
}

export default function MyBookingsPage() {
  const { user } = useAuth()
  const { data: bookings, loading, error, reload } = useFetch(bookingsApi.getMine)

  const [tab, setTab] = useState('upcoming')
  const [isPending, startTransition] = useTransition()

  const grouped = useMemo(() => {
    const groups = { upcoming: [], past: [], cancelled: [] }
    bookings?.forEach((b) => groups[tabOf(b)].push(b))
    return groups
  }, [bookings])

  const visible = grouped[tab]

  const changeTab = (key) => startTransition(() => setTab(key))

  return (
    <>
      <h1>My bookings</h1>
      <p className="muted">Tickets booked by {user.name}.</p>

      {loading && <Spinner />}
      <ErrorBox message={error} onRetry={reload} />

      {bookings?.length > 0 && (
        <div className="tabs" role="tablist">
          {TABS.map((t) => (
            <button
              key={t.key}
              type="button"
              role="tab"
              aria-selected={tab === t.key}
              className={`tab ${tab === t.key ? 'tab-active' : ''}`}
              onClick={() => changeTab(t.key)}
            >
              {t.label}
              <span className="tab-count">{grouped[t.key].length}</span>
            </button>
          ))}
        </div>
      )}

      {!loading && bookings && visible.length === 0 && (
        <EmptyState icon="🎫" title={bookings.length === 0 ? 'No bookings yet' : `No ${tab} bookings`}>
          <Link to="/" className="btn">
            Browse events
          </Link>
        </EmptyState>
      )}

      <div className={`booking-list ${isPending ? 'is-stale' : ''}`}>
        {visible.map((b) => (
          <Link
            key={b.id}
            to={b.status === 'Pending' ? `/checkout/${b.reference}` : `/bookings/${b.reference}`}
            className={`booking-row ${b.status === 'Cancelled' ? 'booking-cancelled' : ''}`}
          >
            <div className="booking-event">
              <div className="booking-thumb">
                <EventImage src={b.eventImageUrl} />
              </div>
              <div>
                <strong>{b.eventTitle}</strong>
                <p className="muted small">
                  {b.venue} · {formatDateTime(b.eventStartsAt)}
                </p>
              </div>
            </div>
            <div className="chips">
              {b.seats.map((s) => (
                <span key={s} className="chip">
                  {s}
                </span>
              ))}
            </div>
            <div className="right">
              {b.status === 'Cancelled' && <span className="pill pill-red">Cancelled</span>}
              {b.status === 'Pending' && <HoldBadge expiresAt={b.holdExpiresAt} />}
              {b.status === 'Confirmed' && <strong>{formatPrice(b.totalAmount)}</strong>}
              {b.checkedInAt && <span className="pill pill-green">Checked in</span>}
              <p className="muted small">{b.reference}</p>
            </div>
          </Link>
        ))}
      </div>
    </>
  )
}
