import axios from 'axios'

const api = axios.create({ timeout: 10000 })

export const AUTH_STORAGE_KEY = 'auth'

// read on load so the first request after a refresh already has the token
let authToken = readSavedToken()
let onUnauthorized = null

function readSavedToken() {
  try {
    const saved = JSON.parse(localStorage.getItem(AUTH_STORAGE_KEY))
    if (!saved?.token || new Date(saved.expiresAt) <= new Date()) return null
    return saved.token
  } catch {
    return null
  }
}

export function setAuthToken(token) {
  authToken = token
}

export function setUnauthorizedHandler(handler) {
  onUnauthorized = handler
}

api.interceptors.request.use((config) => {
  if (authToken) {
    config.headers.Authorization = `Bearer ${authToken}`
  }
  return config
})

api.interceptors.response.use(
  (res) => res,
  (err) => {
    if (err?.response?.status === 401 && err.config?.headers?.Authorization && onUnauthorized) {
      onUnauthorized()
    }
    return Promise.reject(err)
  },
)

export const authApi = {
  login: (payload) => api.post('/api/auth/login', payload).then((res) => res.data),
  register: (payload) => api.post('/api/auth/register', payload).then((res) => res.data),
  me: () => api.get('/api/auth/me').then((res) => res.data),
  forgotPassword: (email) => api.post('/api/auth/forgot-password', { email }).then((res) => res.data),
  resetPassword: (token, newPassword) => api.post('/api/auth/reset-password', { token, newPassword }),
}

export const eventsApi = {
  getAll: () => api.get('/api/events').then((res) => res.data),
  getById: (id) => api.get(`/api/events/${id}`).then((res) => res.data),
  create: (payload) => api.post('/api/events', payload).then((res) => res.data),
  update: (id, payload) => api.put(`/api/events/${id}`, payload).then((res) => res.data),
  uploadImage: (file) => {
    const form = new FormData()
    form.append('file', file)
    return api.post('/api/events/images', form, { timeout: 30000 }).then((res) => res.data)
  },
}

export const bookingsApi = {
  hold: (payload) => api.post('/api/bookings', payload).then((res) => res.data),
  createPayment: (reference) => api.post(`/api/bookings/${reference}/payment`).then((res) => res.data),
  confirm: (reference, payment = {}) =>
    api.post(`/api/bookings/${reference}/confirm`, payment).then((res) => res.data),
  syncPayment: (reference) => api.post(`/api/bookings/${reference}/sync-payment`).then((res) => res.data),
  releaseHold: (reference) => api.delete(`/api/bookings/${reference}/hold`),
  getByReference: (reference) => api.get(`/api/bookings/${reference}`).then((res) => res.data),
  getMine: () => api.get('/api/bookings/mine').then((res) => res.data),
  cancel: (reference) => api.post(`/api/bookings/${reference}/cancel`).then((res) => res.data),
}

export const paymentsApi = {
  mode: () => api.get('/api/payments/mode').then((res) => res.data.mode),
}

export const adminApi = {
  checkIn: (code) => api.post('/api/checkin', { code }).then((res) => res.data),
  dashboard: () =>
    api
      .get('/api/dashboard', { params: { utcOffsetMinutes: -new Date().getTimezoneOffset() } })
      .then((res) => res.data),
}

export function getErrorMessage(err) {
  const data = err?.response?.data
  if (typeof data === 'string' && data) return data
  if (data?.detail) return data.detail
  if (data?.errors) return Object.values(data.errors).flat().join(' ')
  if (data?.title) return data.title
  if (err?.response?.status === 401) return 'Please log in to continue.'
  if (err?.response?.status === 403) return "You don't have permission to do that."
  if (err?.response?.status === 429) return 'Too many attempts. Please wait a few minutes and try again.'
  if (!err?.response) return 'Cannot reach the server. Is the API running?'
  return 'Something went wrong. Please try again.'
}
