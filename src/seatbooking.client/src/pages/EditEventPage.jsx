import { useCallback } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { eventsApi } from '../api/client'
import useFetch from '../hooks/useFetch'
import { useToast } from '../context/ToastContext'
import EventForm from '../components/EventForm'
import { ErrorBox, Spinner } from '../components/Status'
import { toDateTimeInput } from '../utils'

export default function EditEventPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const { showToast } = useToast()

  const fetchEvent = useCallback(() => eventsApi.getById(id), [id])
  const { data: event, loading, error } = useFetch(fetchEvent)

  if (loading) return <Spinner />
  if (error) return <ErrorBox message={error} />

  const bookedCount = event.seats.filter((s) => s.status === 'Booked').length

  const initialValues = {
    title: event.title,
    description: event.description ?? '',
    venue: event.venue,
    startsAt: toDateTimeInput(event.startsAt),
    imageUrl: event.imageUrl,
    categories: event.categories.map((c) => ({
      id: c.id,
      name: c.name,
      price: c.price,
      rows: c.rows,
      totalSeats: c.totalSeats,
    })),
  }

  const handleSubmit = async (values) => {
    const { title, description, venue, startsAt, imageUrl } = values
    const categories = values.categories.map(({ id, name, price }) => ({ id, name, price }))
    await eventsApi.update(event.id, { title, description, venue, startsAt, imageUrl, categories })
    showToast('Event updated')
    navigate(`/events/${event.id}`)
  }

  return (
    <div className="form-page">
      <Link to={`/events/${event.id}`} className="back-link">
        ← Back to event
      </Link>
      <h1>Edit event</h1>
      <p className="muted">
        The seat layout can't be changed after the event is created.
        {bookedCount > 0 && ` ${bookedCount} seats are already booked, a new price only applies to new bookings.`}
      </p>

      <EventForm
        initialValues={initialValues}
        submitLabel="Save changes"
        savingLabel="Saving..."
        onSubmit={handleSubmit}
      />
    </div>
  )
}
