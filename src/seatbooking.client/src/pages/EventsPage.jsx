import { useDeferredValue, useMemo } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { eventsApi } from '../api/client'
import useFetch from '../hooks/useFetch'
import { useAuth } from '../context/AuthContext'
import EventCard from '../components/EventCard'
import { EmptyState, ErrorBox, Spinner } from '../components/Status'

const SORTS = {
  date: (a, b) => new Date(a.startsAt) - new Date(b.startsAt),
  priceLow: (a, b) => a.minPrice - b.minPrice,
  priceHigh: (a, b) => b.maxPrice - a.maxPrice,
  seats: (a, b) => b.availableSeats - a.availableSeats,
}

export default function EventsPage() {
  const { data: events, loading, error, reload } = useFetch(eventsApi.getAll)
  const { isAdmin } = useAuth()

  // search and sort live in the url (?q=comedy&sort=priceLow) so they survive refresh / back button
  const [searchParams, setSearchParams] = useSearchParams()
  const search = searchParams.get('q') ?? ''
  const sortBy = SORTS[searchParams.get('sort')] ? searchParams.get('sort') : 'date'

  const deferredSearch = useDeferredValue(search)

  const updateParam = (key, value, defaultValue) => {
    setSearchParams(
      (prev) => {
        const next = new URLSearchParams(prev)
        if (!value || value === defaultValue) next.delete(key)
        else next.set(key, value)
        return next
      },
      { replace: true },
    )
  }

  const visibleEvents = useMemo(() => {
    if (!events) return []

    const term = deferredSearch.trim().toLowerCase()
    return events
      .filter((e) => !term || e.title.toLowerCase().includes(term) || e.venue.toLowerCase().includes(term))
      .sort(SORTS[sortBy])
  }, [events, deferredSearch, sortBy])

  const isStale = search !== deferredSearch

  return (
    <>
      <section className="hero">
        <h1>Find your next live experience</h1>
        <p>Comedy, concerts and shows. Pick your seat and book in seconds.</p>

        <div className="toolbar">
          <input
            className="search-input"
            placeholder="Search events or venues..."
            value={search}
            onChange={(e) => updateParam('q', e.target.value)}
          />
          <select value={sortBy} onChange={(e) => updateParam('sort', e.target.value, 'date')}>
            <option value="date">Sort: Date</option>
            <option value="priceLow">Price: Low to high</option>
            <option value="priceHigh">Price: High to low</option>
            <option value="seats">Most seats left</option>
          </select>
        </div>
      </section>

      {loading && <Spinner text="Loading events..." />}
      <ErrorBox message={error} onRetry={reload} />

      {!loading && !error && visibleEvents.length === 0 && (
        <EmptyState title={search ? 'No events match your search' : 'No upcoming events'}>
          {!search && isAdmin && (
            <Link to="/events/new" className="btn">
              Create the first one
            </Link>
          )}
        </EmptyState>
      )}

      <div className={`event-grid ${isStale ? 'is-stale' : ''}`}>
        {visibleEvents.map((ev) => (
          <EventCard key={ev.id} event={ev} />
        ))}
      </div>
    </>
  )
}
