import { useCallback, useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom'
import { bookingsApi, getErrorMessage, paymentsApi } from '../api/client'
import useFetch from '../hooks/useFetch'
import useCountdown from '../hooks/useCountdown'
import { useToast } from '../context/ToastContext'
import { openRazorpayCheckout } from '../lib/razorpay'
import EventImage from '../components/EventImage'
import { EmptyState, Spinner } from '../components/Status'
import { formatCountdown, formatDateTime, formatPrice } from '../utils'

export default function CheckoutPage() {
  const { reference } = useParams()
  const navigate = useNavigate()
  const { showToast } = useToast()

  const fetchBooking = useCallback(() => bookingsApi.getByReference(reference), [reference])
  const { data: booking, loading, error } = useFetch(fetchBooking)

  const { data: paymentMode } = useFetch(paymentsApi.mode)

  const secondsLeft = useCountdown(booking?.holdExpiresAt)
  const [paying, setPaying] = useState(false)
  const [releasing, setReleasing] = useState(false)

  if (loading) return <Spinner />

  if (error || !booking) {
    return (
      <EmptyState icon="⌛" title="This hold has expired">
        <p>Seats are only held for 10 minutes. Please pick your seats again.</p>
        <Link to="/" className="btn">
          Browse events
        </Link>
      </EmptyState>
    )
  }

  if (booking.status !== 'Pending') return <Navigate to={`/bookings/${booking.reference}`} replace />

  const expired = secondsLeft <= 0
  const urgent = secondsLeft <= 60

  const handlePay = async () => {
    setPaying(true)
    try {
      // the Razorpay order is created only here, once per click
      const order = await bookingsApi.createPayment(booking.reference)

      let payment = {}
      if (order.mode === 'razorpay') {
        payment = await openRazorpayCheckout(order)
        if (!payment) {
          setPaying(false)
          return
        }
      }

      const confirmed = await bookingsApi.confirm(booking.reference, payment)
      showToast(`Booked ${confirmed.seats.join(', ')}!`)
      navigate(`/bookings/${confirmed.reference}`, { replace: true })
    } catch (err) {
      showToast(err.response ? getErrorMessage(err) : err.message, 'error')
      setPaying(false)
    }
  }

  const handleRelease = async () => {
    setReleasing(true)
    try {
      await bookingsApi.releaseHold(booking.reference)
      showToast('Seats released')
      navigate(`/events/${booking.eventId}`, { replace: true })
    } catch (err) {
      showToast(getErrorMessage(err), 'error')
      setReleasing(false)
    }
  }

  return (
    <div className="checkout">
      <div className={`hold-timer ${urgent ? 'hold-timer-urgent' : ''} ${expired ? 'hold-timer-expired' : ''}`}>
        {expired ? (
          <span>Your hold has expired. The seats are being released.</span>
        ) : (
          <>
            <span>Seats held for you</span>
            <strong>{formatCountdown(secondsLeft)}</strong>
          </>
        )}
      </div>

      <div className="checkout-card">
        <div className="checkout-event">
          <div className="booking-thumb large">
            <EventImage src={booking.eventImageUrl} />
          </div>
          <div>
            <h2>{booking.eventTitle}</h2>
            <p className="muted">
              {booking.venue} · {formatDateTime(booking.eventStartsAt)}
            </p>
          </div>
        </div>

        <div className="dialog-summary">
          <div>
            <span>Seats</span>
            <strong>{booking.seats.join(', ')}</strong>
          </div>
          <div>
            <span>Booking for</span>
            <strong>{booking.customerName}</strong>
          </div>
          <div>
            <span>Reference</span>
            <strong>{booking.reference}</strong>
          </div>
        </div>

        <div className="summary-line">
          <span>Total to pay</span>
          <strong>{formatPrice(booking.totalAmount)}</strong>
        </div>

        <button type="button" className="btn btn-block btn-pay" onClick={handlePay} disabled={paying || expired}>
          {paying ? 'Processing payment...' : `Pay ${formatPrice(booking.totalAmount)}`}
        </button>

        {paymentMode === 'demo' && (
          <p className="demo-note">
            Demo mode: Razorpay keys aren't set, so this confirms the booking without a real payment.
          </p>
        )}

        <button type="button" className="link-btn release-btn" onClick={handleRelease} disabled={paying || releasing}>
          {releasing ? 'Releasing...' : 'Cancel and release seats'}
        </button>
      </div>

      <p className="muted small center">Payments are handled by Razorpay. Test mode cards work without real money.</p>
    </div>
  )
}
