import { lazy, Suspense } from 'react'
import { Route, Routes, useLocation } from 'react-router-dom'
import Navbar from './components/Navbar'
import RequireAuth from './components/RequireAuth'
import EventsPage from './pages/EventsPage'
import EventDetailsPage from './pages/EventDetailsPage'
import BookingSuccessPage from './pages/BookingSuccessPage'
import MyBookingsPage from './pages/MyBookingsPage'
import LoginPage from './pages/LoginPage'
import RegisterPage from './pages/RegisterPage'
import CheckoutPage from './pages/CheckoutPage'
import ErrorBoundary from './components/ErrorBoundary'
import { EmptyState, Spinner } from './components/Status'

// admin pages are only needed by admins, so they're split into their own chunk
const CreateEventPage = lazy(() => import('./pages/CreateEventPage'))
const EditEventPage = lazy(() => import('./pages/EditEventPage'))
const DashboardPage = lazy(() => import('./pages/DashboardPage'))
const CheckInPage = lazy(() => import('./pages/CheckInPage'))

export default function App() {
  const location = useLocation()

  return (
    <>
      <Navbar />
      <main className="container">
        {/* key resets the boundary when you navigate to another page */}
        <ErrorBoundary key={location.pathname}>
          <Suspense fallback={<Spinner />}>
            <Routes>
              <Route path="/" element={<EventsPage />} />
              <Route path="/events/:id" element={<EventDetailsPage />} />
              <Route path="/login" element={<LoginPage />} />
              <Route path="/register" element={<RegisterPage />} />

              <Route
                path="/bookings/:reference"
                element={
                  <RequireAuth>
                    <BookingSuccessPage />
                  </RequireAuth>
                }
              />
              <Route
                path="/my-bookings"
                element={
                  <RequireAuth>
                    <MyBookingsPage />
                  </RequireAuth>
                }
              />

              <Route
                path="/events/new"
                element={
                  <RequireAuth role="Admin">
                    <CreateEventPage />
                  </RequireAuth>
                }
              />

              <Route
                path="/events/:id/edit"
                element={
                  <RequireAuth role="Admin">
                    <EditEventPage />
                  </RequireAuth>
                }
              />
              <Route
                path="/checkout/:reference"
                element={
                  <RequireAuth>
                    <CheckoutPage />
                  </RequireAuth>
                }
              />
              <Route
                path="/admin"
                element={
                  <RequireAuth role="Admin">
                    <DashboardPage />
                  </RequireAuth>
                }
              />
              <Route
                path="/admin/check-in"
                element={
                  <RequireAuth role="Admin">
                    <CheckInPage />
                  </RequireAuth>
                }
              />
              <Route path="*" element={<EmptyState icon="🤔" title="Page not found" />} />
            </Routes>
          </Suspense>
        </ErrorBoundary>
      </main>
    </>
  )
}
