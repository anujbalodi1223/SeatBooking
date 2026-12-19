import { useMemo } from 'react'
import { Link } from 'react-router-dom'
import { adminApi } from '../api/client'
import useFetch from '../hooks/useFetch'
import { ErrorBox, Spinner } from '../components/Status'
import { formatDateTime, formatPrice, plural } from '../utils'

const shortDay = (date) =>
  new Date(`${date}T00:00:00`).toLocaleDateString('en-IN', { day: 'numeric', month: 'short' })

function StatTile({ label, value, note }) {
  return (
    <div className="stat-tile">
      <span>{label}</span>
      <strong>{value}</strong>
      {note && <small>{note}</small>}
    </div>
  )
}

function RevenueChart({ days }) {
  const max = Math.max(...days.map((d) => d.revenue), 1)

  return (
    <div className="bar-chart" role="img" aria-label="Revenue per day for the last 14 days">
      {days.map((d) => (
        <div key={d.date} className="bar-col">
          <div className="bar-track">
            <div className="bar" style={{ height: `${(d.revenue / max) * 100}%` }}>
              <span className="bar-tip">
                <strong>{formatPrice(d.revenue)}</strong>
                {plural(d.tickets, 'ticket')} · {shortDay(d.date)}
              </span>
            </div>
          </div>
          <span className="bar-label">{shortDay(d.date).split(' ')[0]}</span>
        </div>
      ))}
    </div>
  )
}

export default function DashboardPage() {
  const { data, loading, error, reload } = useFetch(adminApi.dashboard)

  const maxCategory = useMemo(() => Math.max(...(data?.revenueByCategory ?? []).map((c) => c.revenue), 1), [data])

  if (loading && !data) return <Spinner text="Loading dashboard..." />
  if (error) return <ErrorBox message={error} onRetry={reload} />

  const checkInRate = data.confirmedBookings ? Math.round((data.checkedIn / data.confirmedBookings) * 100) : 0
  const last14 = data.revenueByDay.reduce((sum, d) => sum + d.revenue, 0)

  return (
    <div className="dashboard">
      <div className="dashboard-head">
        <div>
          <h1>Dashboard</h1>
          <p className="muted">Sales and attendance across all events.</p>
        </div>
        <div className="dashboard-actions">
          <Link to="/admin/check-in" className="btn btn-outline">
            Check-in
          </Link>
          <Link to="/events/new" className="btn">
            + Create event
          </Link>
        </div>
      </div>

      <div className="stat-grid">
        <StatTile label="Total revenue" value={formatPrice(data.totalRevenue)} note={`${formatPrice(last14)} in last 14 days`} />
        <StatTile label="Tickets sold" value={data.ticketsSold} note={plural(data.confirmedBookings, 'booking')} />
        <StatTile label="Checked in" value={data.checkedIn} note={`${checkInRate}% of bookings`} />
        <StatTile label="Upcoming events" value={data.upcomingEvents} note={plural(data.cancelledBookings, 'cancellation')} />
      </div>

      <div className="dashboard-row">
        <section className="panel">
          <h3>Revenue, last 14 days</h3>
          <RevenueChart days={data.revenueByDay} />
        </section>

        <section className="panel">
          <h3>Revenue by category</h3>
          {data.revenueByCategory.length === 0 ? (
            <p className="muted">No tickets sold yet.</p>
          ) : (
            <div className="hbar-list">
              {data.revenueByCategory.map((c) => (
                <div key={c.category} className="hbar-row" title={plural(c.tickets, 'ticket')}>
                  <div className="hbar-text">
                    <span>{c.category}</span>
                    <strong>{formatPrice(c.revenue)}</strong>
                  </div>
                  <div className="hbar-track">
                    <div className="hbar" style={{ width: `${(c.revenue / maxCategory) * 100}%` }} />
                  </div>
                  <small className="muted">{plural(c.tickets, 'ticket')}</small>
                </div>
              ))}
            </div>
          )}
        </section>
      </div>

      <section className="panel">
        <h3>Events</h3>
        <div className="table-wrap">
          <table className="events-table">
            <thead>
              <tr>
                <th>Event</th>
                <th>Sold</th>
                <th>On hold</th>
                <th>Checked in</th>
                <th className="num">Revenue</th>
              </tr>
            </thead>
            <tbody>
              {data.events.map((e) => {
                const percent = e.capacity ? Math.round((e.sold / e.capacity) * 100) : 0
                const past = new Date(e.startsAt) < new Date()
                return (
                  <tr key={e.id} className={past ? 'row-past' : ''}>
                    <td>
                      <Link to={`/events/${e.id}`} className="table-title">
                        {e.title}
                      </Link>
                      <span className="muted small">
                        {formatDateTime(e.startsAt)}
                        {past && ' · finished'}
                      </span>
                    </td>
                    <td>
                      <div className="occupancy">
                        <div className="hbar-track">
                          <div className="hbar" style={{ width: `${percent}%` }} />
                        </div>
                        <span>
                          {e.sold}/{e.capacity} <small className="muted">({percent}%)</small>
                        </span>
                      </div>
                    </td>
                    <td>{e.held}</td>
                    <td>{e.checkedIn}</td>
                    <td className="num">
                      <strong>{formatPrice(e.revenue)}</strong>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  )
}
