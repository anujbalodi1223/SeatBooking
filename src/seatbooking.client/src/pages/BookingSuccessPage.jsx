import { useCallback, useState } from 'react'
import { Link, Navigate, useParams } from 'react-router-dom'
import { bookingsApi, getErrorMessage } from '../api/client'
import useFetch from '../hooks/useFetch'
import { useToast } from '../context/ToastContext'
import ConfirmDialog from '../components/ConfirmDialog'
import TicketQr from '../components/TicketQr'
import { ErrorBox, Spinner } from '../components/Status'
import { formatDateTime, formatPrice } from '../utils'

export default function BookingSuccessPage() {
  const { reference } = useParams()
  const { showToast } = useToast()
  const fetchBooking = useCallback(() => bookingsApi.getByReference(reference), [reference])
  const { data, loading, error } = useFetch(fetchBooking)

  const [updated, setUpdated] = useState(null)
  const [confirming, setConfirming] = useState(false)
  const [cancelling, setCancelling] = useState(false)

  const closeDialog = useCallback(() => setConfirming(false), [])

  if (loading) return <Spinner />
  if (error) return <ErrorBox message={error} />

  const booking = updated ?? data
  if (booking.status === 'Pending') return <Navigate to={`/checkout/${booking.reference}`} replace />

  const isCancelled = booking.status === 'Cancelled'

  const handleCancel = async () => {
    setCancelling(true)
    try {
      setUpdated(await bookingsApi.cancel(booking.reference))
      showToast('Booking cancelled. Your seats are released.')
    } catch (err) {
      showToast(getErrorMessage(err), 'error')
    } finally {
      setCancelling(false)
      setConfirming(false)
    }
  }

  return (
    <div className="ticket-wrap">
      {isCancelled ? (
        <>
          <div className="success-icon cancelled-icon">✕</div>
          <h1>Booking cancelled</h1>
          <p className="muted">Cancelled on {formatDateTime(booking.cancelledAt)}. These seats are free for others now.</p>
        </>
      ) : (
        <>
          <div className="success-icon">✓</div>
          <h1>You're going!</h1>
          <p className="muted">
            {booking.checkedInAt
              ? `Checked in at the entry on ${formatDateTime(booking.checkedInAt)}. Enjoy the show!`
              : 'Booking confirmed. Show the QR code at the entry.'}
          </p>
        </>
      )}

      <div className={`ticket ${isCancelled ? 'ticket-cancelled' : ''}`}>
        <div className="ticket-main">
          <span className="muted small">EVENT</span>
          <h2>{booking.eventTitle}</h2>
          <p>📍 {booking.venue}</p>
          <p>🕒 {formatDateTime(booking.eventStartsAt)}</p>

          <div className="ticket-grid">
            <div>
              <span className="muted small">SEATS</span>
              <strong>{booking.seats.join(', ')}</strong>
            </div>
            <div>
              <span className="muted small">{isCancelled ? 'AMOUNT' : booking.paymentProvider === 'Demo' ? 'PAID (DEMO)' : 'PAID'}</span>
              <strong>{formatPrice(booking.totalAmount)}</strong>
            </div>
            <div>
              <span className="muted small">NAME</span>
              <strong>{booking.customerName}</strong>
            </div>
          </div>
        </div>

        <div className="ticket-stub">
          {booking.ticketCode && !isCancelled && <TicketQr code={booking.ticketCode} size={128} />}
          <span className="muted small">REF</span>
          <strong>{booking.reference}</strong>
          {booking.checkedInAt && <span className="checked-in-tag">Checked in</span>}
        </div>
      </div>

      <div className="actions">
        <Link to="/my-bookings" className="btn btn-outline">
          My bookings
        </Link>
        <Link to="/" className="btn">
          Browse more events
        </Link>
      </div>

      {booking.canCancel && (
        <div className="cancel-section">
          <button type="button" className="btn btn-danger-outline" onClick={() => setConfirming(true)}>
            Cancel booking
          </button>
          <p className="muted small">Free cancellation up to 2 hours before the event.</p>
        </div>
      )}

      <ConfirmDialog
        open={confirming}
        title="Cancel this booking?"
        confirmLabel="Yes, cancel"
        cancelLabel="Keep booking"
        busy={cancelling}
        busyLabel="Cancelling..."
        onConfirm={handleCancel}
        onClose={closeDialog}
      >
        <p>Your seats will be released and other people will be able to book them. This can't be undone.</p>

        <div className="dialog-summary">
          <div>
            <span>Event</span>
            <strong>{booking.eventTitle}</strong>
          </div>
          <div>
            <span>When</span>
            <strong>{formatDateTime(booking.eventStartsAt)}</strong>
          </div>
          <div>
            <span>Seats</span>
            <strong>{booking.seats.join(', ')}</strong>
          </div>
          <div>
            <span>Amount</span>
            <strong>{formatPrice(booking.totalAmount)}</strong>
          </div>
        </div>
      </ConfirmDialog>

      {!isCancelled && !booking.canCancel && (
        <p className="muted small center">Bookings can be cancelled up to 2 hours before the event.</p>
      )}
    </div>
  )
}
