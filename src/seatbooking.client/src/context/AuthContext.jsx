import { createContext, useCallback, useContext, useEffect, useMemo } from 'react'
import { useNavigate } from 'react-router-dom'
import { AUTH_STORAGE_KEY, authApi, setAuthToken, setUnauthorizedHandler } from '../api/client'
import useLocalStorage from '../hooks/useLocalStorage'
import { useToast } from './ToastContext'

const AuthContext = createContext(null)

const isExpired = (auth) => !auth?.expiresAt || new Date(auth.expiresAt) <= new Date()

export function AuthProvider({ children }) {
  const [savedAuth, setSavedAuth] = useLocalStorage(AUTH_STORAGE_KEY, null)
  const navigate = useNavigate()
  const { showToast } = useToast()

  const auth = savedAuth && !isExpired(savedAuth) ? savedAuth : null

  const saveAuth = useCallback(
    (data) => {
      // set before navigating, the next page fetches straight away
      setAuthToken(data?.token ?? null)
      setSavedAuth(data)
    },
    [setSavedAuth],
  )

  const login = useCallback(async (credentials) => saveAuth(await authApi.login(credentials)), [saveAuth])
  const register = useCallback(async (details) => saveAuth(await authApi.register(details)), [saveAuth])
  const logout = useCallback(() => saveAuth(null), [saveAuth])

  const expireSession = useCallback(() => {
    logout()
    showToast('Your session has expired. Please log in again.', 'error')
    navigate('/login')
  }, [logout, showToast, navigate])

  useEffect(() => {
    setUnauthorizedHandler(expireSession)
    return () => setUnauthorizedHandler(null)
  }, [expireSession])

  useEffect(() => {
    if (!savedAuth) return
    if (isExpired(savedAuth)) {
      logout()
      return
    }
    const msLeft = new Date(savedAuth.expiresAt) - new Date()
    const timer = setTimeout(expireSession, msLeft)
    return () => clearTimeout(timer)
  }, [savedAuth, logout, expireSession])

  const value = useMemo(
    () => ({
      user: auth?.user ?? null,
      isLoggedIn: !!auth,
      isAdmin: auth?.user?.role === 'Admin',
      login,
      register,
      logout,
    }),
    [auth, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export const useAuth = () => useContext(AuthContext)
