import { useCallback, useEffect, useMemo, useReducer, useRef, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { bookingsApi, eventsApi, getErrorMessage } from '../api/client'
import useFetch from '../hooks/useFetch'
import { useToast } from '../context/ToastContext'
import { useAuth } from '../context/AuthContext'
import SeatMap from '../components/SeatMap'
import BookingSummary from '../components/BookingSummary'
import EventImage from '../components/EventImage'
import { ErrorBox, Spinner } from '../components/Status'
import { formatDateTime, formatPrice, priceRange } from '../utils'

const MAX_SEATS = 10

function selectionReducer(state, action) {
  switch (action.type) {
    case 'toggle': {
      if (state.includes(action.id)) return state.filter((id) => id !== action.id)
      if (state.length >= MAX_SEATS) return state
      return [...state, action.id]
    }
    case 'clear':
      return []
    default:
      return state
  }
}

export default function EventDetailsPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const { showToast } = useToast()
  const { isAdmin } = useAuth()

  const fetchEvent = useCallback(() => eventsApi.getById(id), [id])
  const { data: event, loading, error, reload } = useFetch(fetchEvent)

  const [selectedIds, dispatch] = useReducer(selectionReducer, [])
  const [submitting, setSubmitting] = useState(false)

  const seatMapRef = useRef(null)
  const lostSeatIds = useRef([])

  const toggleSeat = useCallback((seat) => dispatch({ type: 'toggle', id: seat.id }), [])
  const clearSelection = useCallback(() => dispatch({ type: 'clear' }), [])

  const selectedSeats = useMemo(
    () => (event ? event.seats.filter((s) => selectedIds.includes(s.id)) : []),
    [event, selectedIds],
  )

  const availableCount = useMemo(
    () => (event ? event.seats.filter((s) => s.status === 'Available').length : 0),
    [event],
  )

  const categoryIndex = useMemo(
    () => Object.fromEntries((event?.categories ?? []).map((c, i) => [c.id, i])),
    [event],
  )

  const handleHold = async () => {
    setSubmitting(true)
    try {
      const booking = await bookingsApi.hold({ eventId: event.id, seatIds: selectedIds })
      navigate(`/checkout/${booking.reference}`)
    } catch (err) {
      showToast(getErrorMessage(err), 'error')

      if (err?.response?.status === 409) {
        lostSeatIds.current = selectedIds
        dispatch({ type: 'clear' })
        reload()
      }
    } finally {
      setSubmitting(false)
    }
  }

  // after a 409 the map reloads; once it has, point out the seats someone else took
  useEffect(() => {
    if (lostSeatIds.current.length === 0 || !event) return

    const taken = lostSeatIds.current.filter((seatId) =>
      event.seats.some((s) => s.id === seatId && s.status !== 'Available'),
    )
    seatMapRef.current?.highlightSeats(taken)
    lostSeatIds.current = []
  }, [event])

  if (loading && !event) return <Spinner />
  if (error) return <ErrorBox message={error} onRetry={reload} />

  const prices = event.categories.map((c) => c.price)

  return (
    <>
      <Link to="/" className="back-link">
        ← All events
      </Link>

      {event.imageUrl && (
        <div className="event-banner">
          <EventImage src={event.imageUrl} alt={event.title} />
        </div>
      )}

      <section className="event-hero">
        <div>
          <h1>{event.title}</h1>
          {event.description && <p>{event.description}</p>}
          <div className="meta">
            <span>📍 {event.venue}</span>
            <span>🕒 {formatDateTime(event.startsAt)}</span>
            <span>🎫 {priceRange(Math.min(...prices), Math.max(...prices))}</span>
          </div>

          <div className="category-chips">
            {event.categories.map((c, i) => (
              <span key={c.id} className={`category-chip cat-${i}`}>
                <i />
                {c.name} · {formatPrice(c.price)}
                <small>
                  {c.availableSeats} left · Row{c.rows.includes('-') ? 's' : ''} {c.rows}
                </small>
              </span>
            ))}
          </div>
        </div>
        <div className="hero-side">
          <div className="seats-left">
            <strong>{availableCount}</strong>
            <span>seats left</span>
          </div>
          {isAdmin && (
            <Link to={`/events/${event.id}/edit`} className="btn btn-outline btn-small">
              Edit event
            </Link>
          )}
        </div>
      </section>

      <div className="details-layout">
        <div>
          <SeatMap
            ref={seatMapRef}
            seats={event.seats}
            categories={event.categories}
            selectedIds={selectedIds}
            onToggle={toggleSeat}
          />
          <p className="muted small center">You can book up to {MAX_SEATS} seats at a time.</p>
        </div>

        <BookingSummary
          selectedSeats={selectedSeats}
          categories={event.categories}
          categoryIndex={categoryIndex}
          submitting={submitting}
          onSubmit={handleHold}
          onClear={clearSelection}
        />
      </div>
    </>
  )
}
