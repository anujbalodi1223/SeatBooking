import { NavLink, useNavigate } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'

export default function Navbar() {
  const { user, isLoggedIn, isAdmin, logout } = useAuth()
  const navigate = useNavigate()

  const handleLogout = () => {
    logout()
    navigate('/')
  }

  return (
    <header className="navbar">
      <div className="navbar-inner">
        <NavLink to="/" className="brand">
          <span className="brand-icon">🎟</span> SeatBooking
        </NavLink>

        <nav>
          <NavLink to="/" end>
            Events
          </NavLink>
          <NavLink to="/guide">How it works</NavLink>

          {isLoggedIn ? (
            <>
              <NavLink to="/my-bookings">My bookings</NavLink>
              {isAdmin && (
                <>
                  <NavLink to="/admin" end>
                    Dashboard
                  </NavLink>
                  <NavLink to="/admin/check-in">Check-in</NavLink>
                </>
              )}
              <span className="nav-user" title={user.email}>
                {user.name.split(' ')[0]}
                {isAdmin && <span className="role-tag">Admin</span>}
              </span>
              <button type="button" className="nav-logout" onClick={handleLogout}>
                Log out
              </button>
            </>
          ) : (
            <>
              <NavLink to="/login">Log in</NavLink>
              <NavLink to="/register" className="nav-cta">
                Sign up
              </NavLink>
            </>
          )}
        </nav>
      </div>
    </header>
  )
}
