import { Link } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import { DEMO_ADMIN } from '../utils'

const userSteps = [
  ['Pick an event', 'Open any event on the Events page and look at the seat map. Each colour is a price category.'],
  ['Choose your seats', 'Click the seats you want and press Continue to payment. Seats are held for you for 10 minutes.'],
  [
    'Pay',
    'Payments run in Razorpay test mode, no real money. In the Razorpay window choose Netbanking, any bank, then Success.',
  ],
  ['Get your ticket', 'Your ticket with a QR code opens right away and is also sent to your email.'],
  ['Changed your mind?', 'Cancel from the ticket page up to 2 hours before the event and the payment is refunded.'],
]

const adminSteps = [
  ['Add an event', 'Open the Dashboard and press "+ Create event". Add a title, venue, date, a picture and up to 5 seat categories with their own price and rows.'],
  ['Edit an event', 'Open the event and press "Edit event" to change details, the picture, category names or prices.'],
  ['Watch sales', 'The Dashboard shows revenue, tickets sold, sales per day and how full each event is.'],
  ['Check people in', 'Open Check-in at the venue and scan the QR code on a ticket with the camera, or paste the code. A ticket can only be used once.'],
  ['Help a customer', 'Admins can open and cancel any booking, for example when someone can\'t come.'],
]

function Steps({ steps }) {
  return (
    <ol className="guide-steps">
      {steps.map(([title, text]) => (
        <li key={title}>
          <strong>{title}</strong>
          <p>{text}</p>
        </li>
      ))}
    </ol>
  )
}

export default function GuidePage() {
  const { isAdmin, isLoggedIn } = useAuth()

  return (
    <div className="guide-page">
      <h1>How it works</h1>
      <p className="muted">SeatBooking is a demo ticketing app. Everything here is free to try.</p>

      <section className="guide-card">
        <h2>🎟 Booking a seat</h2>
        <Steps steps={userSteps} />
        {!isLoggedIn && (
          <Link to="/register" className="btn">
            Create a free account
          </Link>
        )}
      </section>

      <section className="guide-card">
        <h2>🛠 Running events (admin)</h2>
        {!isAdmin && (
          <div className="demo-box inline">
            <div>
              <strong>Demo admin account</strong>
              <p>
                <code>{DEMO_ADMIN.email}</code> / <code>{DEMO_ADMIN.password}</code>
              </p>
            </div>
            {!isLoggedIn && (
              <Link to="/login" className="btn btn-outline btn-small">
                Log in
              </Link>
            )}
          </div>
        )}
        <Steps steps={adminSteps} />
        {isAdmin && (
          <div className="button-row">
            <Link to="/events/new" className="btn">
              + Create event
            </Link>
            <Link to="/admin" className="btn btn-outline">
              Dashboard
            </Link>
          </div>
        )}
      </section>
    </div>
  )
}
