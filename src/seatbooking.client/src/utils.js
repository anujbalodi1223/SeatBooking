export const formatPrice = (amount) => `₹${Number(amount).toLocaleString('en-IN')}`

export const formatDateTime = (value) =>
  new Date(value).toLocaleString('en-IN', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  })

export const dateParts = (value) => {
  const d = new Date(value)
  return {
    day: d.getDate(),
    month: d.toLocaleString('en-IN', { month: 'short' }).toUpperCase(),
  }
}

export const toDateTimeInput = (value) => {
  const d = new Date(value)
  const local = new Date(d.getTime() - d.getTimezoneOffset() * 60000)
  return local.toISOString().slice(0, 16)
}

export const priceRange = (min, max) => (min === max ? formatPrice(min) : `${formatPrice(min)} - ${formatPrice(max)}`)

export const formatCountdown = (totalSeconds) => {
  const s = Math.max(0, totalSeconds)
  return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`
}

export const plural = (count, word) => `${count} ${word}${count === 1 ? '' : 's'}`

// After login, go back only to pages anyone can open (an event or an admin page).
// Bookings and tickets belong to one user, so after a login those go to the events list.
export function pageAfterLogin(from) {
  if (typeof from === 'string' && (from.startsWith('/events/') || from.startsWith('/admin'))) return from
  return '/'
}

// seeded by the server on first start (DevDatabaseSetup), shown on the login page for people trying the demo
export const DEMO_ADMIN = { email: 'admin@seatbooking.dev', password: 'Admin@123' }
