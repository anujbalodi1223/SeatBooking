import { useCallback, useEffect, useRef, useState } from 'react'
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
  const [checking, setChecking] = useState(false)
  const [payError, setPayError] = useState('')
  const [attempted, setAttempted] = useState(false)
  const checkedOnLoad = useRef(false)

  const goToTicket = useCallback(
    (confirmed) => {
      showToast(`Booked ${confirmed.seats.join(', ')}!`)
      navigate(`/bookings/${confirmed.reference}`, { replace: true })
    },
    [navigate, showToast],
  )

  // Asks the server to check with Razorpay whether this booking was paid.
  // Covers the case where the payment went through but the popup never reported back.
  const checkPaymentStatus = useCallback(async () => {
    try {
      const latest = await bookingsApi.syncPayment(reference)
      if (latest.status === 'Confirmed') {
        goToTicket(latest)
        return true
      }
    } catch (err) {
      setPayError(getErrorMessage(err))
    }
    return false
  }, [reference, goToTicket])

  const isPending = booking?.status === 'Pending'

  useEffect(() => {
    if (!isPending || paymentMode !== 'razorpay' || checkedOnLoad.current) return
    checkedOnLoad.current = true
    checkPaymentStatus()
  }, [isPending, paymentMode, checkPaymentStatus])

  // after a payment attempt that didn't confirm, keep checking for a little while
  useEffect(() => {
    if (!attempted || !isPending || paymentMode !== 'razorpay') return
    const timer = setInterval(checkPaymentStatus, 10000)
    return () => clearInterval(timer)
  }, [attempted, isPending, paymentMode, checkPaymentStatus])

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

  const handleCheck = async () => {
    setChecking(true)
    setPayError('')
    const paid = await checkPaymentStatus()
    if (!paid) setPayError((prev) => prev || "We couldn't find a payment for this booking yet. If you just paid, wait a few seconds and check again.")
    setChecking(false)
  }

  const handlePay = async () => {
    setPaying(true)
    setPayError('')
    try {
      // the Razorpay order is created only here, once per click
      const order = await bookingsApi.createPayment(booking.reference)

      let payment = {}
      if (order.mode === 'razorpay') {
        setAttempted(true)
        payment = await openRazorpayCheckout(order)

        // popup closed without reporting a payment: it may still have gone through
        if (!payment) {
          if (!(await checkPaymentStatus())) setPaying(false)
          return
        }
      }

      goToTicket(await bookingsApi.confirm(booking.reference, payment))
    } catch (err) {
      if (await checkPaymentStatus()) return
      setPayError(err.response ? getErrorMessage(err) : err.message)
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

        {payError && <p className="pay-error">{payError}</p>}

        {paymentMode === 'razorpay' && (
          <button type="button" className="link-btn check-btn" onClick={handleCheck} disabled={checking || paying}>
            {checking ? 'Checking with Razorpay...' : 'Paid already? Check payment status'}
          </button>
        )}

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
