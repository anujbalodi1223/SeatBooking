import { memo } from 'react'
import { Link } from 'react-router-dom'
import EventImage from './EventImage'
import { dateParts, formatDateTime, formatPrice } from '../utils'

function EventCard({ event }) {
  const { day, month } = dateParts(event.startsAt)
  const soldOut = event.availableSeats === 0
  const fewLeft = !soldOut && event.availableSeats <= 10
  const filledPercent = Math.round(((event.totalSeats - event.availableSeats) / event.totalSeats) * 100)

  return (
    <Link to={`/events/${event.id}`} className="event-card">
      <div className="event-card-top">
        <EventImage src={event.imageUrl} className="event-card-img" />

        <div className="date-badge">
          <strong>{day}</strong>
          <span>{month}</span>
        </div>
        {soldOut && <span className="pill pill-red">Sold out</span>}
        {fewLeft && <span className="pill pill-amber">Filling fast</span>}
      </div>

      <div className="event-card-body">
        <h3>{event.title}</h3>
        <p className="muted">📍 {event.venue}</p>
        <p className="muted">🕒 {formatDateTime(event.startsAt)}</p>

        <div className="progress">
          <div className="progress-bar" style={{ width: `${filledPercent}%` }} />
        </div>

        <div className="event-card-footer">
          <span className="price">
            {event.minPrice !== event.maxPrice && <small>from </small>}
            {formatPrice(event.minPrice)}
          </span>
          <span className="muted small">
            {event.availableSeats} / {event.totalSeats} seats left
          </span>
        </div>
      </div>
    </Link>
  )
}

export default memo(EventCard)
