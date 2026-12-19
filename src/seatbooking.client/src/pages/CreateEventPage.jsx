import { useNavigate } from 'react-router-dom'
import { eventsApi } from '../api/client'
import { useToast } from '../context/ToastContext'
import EventForm from '../components/EventForm'

const initialValues = {
  title: '',
  description: '',
  venue: '',
  startsAt: '',
  seatsPerRow: 10,
  imageUrl: null,
  categories: [
    { name: 'Gold', price: 999, rows: 2 },
    { name: 'Silver', price: 499, rows: 4 },
  ],
}

export default function CreateEventPage() {
  const navigate = useNavigate()
  const { showToast } = useToast()

  const handleSubmit = async (values) => {
    const created = await eventsApi.create(values)
    showToast('Event created')
    navigate(`/events/${created.id}`)
  }

  return (
    <div className="form-page">
      <h1>Create an event</h1>
      <p className="muted">Seats are generated from the categories below, front rows first.</p>

      <EventForm
        initialValues={initialValues}
        showLayout
        submitLabel="Create event"
        savingLabel="Creating..."
        onSubmit={handleSubmit}
      />
    </div>
  )
}
