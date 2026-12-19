import { Link, Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import { EmptyState } from './Status'

export default function RequireAuth({ role, children }) {
  const { isLoggedIn, user } = useAuth()
  const location = useLocation()

  if (!isLoggedIn) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (role && user.role !== role) {
    return (
      <EmptyState icon="🔒" title="You don't have access to this page">
        <Link to="/" className="btn">
          Back to events
        </Link>
      </EmptyState>
    )
  }

  return children
}
