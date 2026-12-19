import { useEffect, useMemo, useRef, useState } from 'react'
import { eventsApi, getErrorMessage } from '../api/client'
import { ErrorBox } from './Status'
import { formatPrice } from '../utils'

const MAX_IMAGE_MB = 2
const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp']
const MAX_CATEGORIES = 5
const MAX_ROWS = 26
const SUGGESTED_NAMES = ['VIP', 'Gold', 'Silver', 'Bronze', 'Balcony']

let nextKey = 1

export default function EventForm({ initialValues, showLayout, submitLabel, savingLabel, onSubmit }) {
  const [form, setForm] = useState(initialValues)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')

  const [imageUrl, setImageUrl] = useState(initialValues.imageUrl ?? null)
  const [imageFile, setImageFile] = useState(null)
  const [previewUrl, setPreviewUrl] = useState(null)
  const previewRef = useRef(null)

  const setImage = (file) => {
    if (previewRef.current) URL.revokeObjectURL(previewRef.current)
    previewRef.current = file ? URL.createObjectURL(file) : null
    setPreviewUrl(previewRef.current)
    setImageFile(file)
  }

  useEffect(() => {
    return () => {
      if (previewRef.current) URL.revokeObjectURL(previewRef.current)
    }
  }, [])

  const [categories, setCategories] = useState(() =>
    initialValues.categories.map((c) => ({ ...c, key: c.id ?? nextKey++ })),
  )

  const { totalRows, totalSeats, maxRevenue } = useMemo(() => {
    const seatsIn = (c) => (showLayout ? c.rows * form.seatsPerRow : c.totalSeats)
    return {
      totalRows: categories.reduce((sum, c) => sum + Number(c.rows || 0), 0),
      totalSeats: categories.reduce((sum, c) => sum + seatsIn(c), 0),
      maxRevenue: categories.reduce((sum, c) => sum + seatsIn(c) * c.price, 0),
    }
  }, [categories, form.seatsPerRow, showLayout])

  const updateCategory = (key, field, value) =>
    setCategories((prev) => prev.map((c) => (c.key === key ? { ...c, [field]: value } : c)))

  const addCategory = () => {
    const name = SUGGESTED_NAMES.find((n) => !categories.some((c) => c.name === n)) ?? ''
    setCategories((prev) => [...prev, { key: nextKey++, name, price: 499, rows: 2 }])
  }

  const removeCategory = (key) => setCategories((prev) => prev.filter((c) => c.key !== key))

  const handleChange = (e) => {
    const { name, value, type } = e.target
    setForm((prev) => ({ ...prev, [name]: type === 'number' ? Number(value) : value }))
  }

  const handleImageChange = (e) => {
    const file = e.target.files?.[0]
    if (!file) return

    if (!IMAGE_TYPES.includes(file.type)) {
      setError('Please pick a JPG, PNG or WEBP image.')
      e.target.value = ''
      return
    }
    if (file.size > MAX_IMAGE_MB * 1024 * 1024) {
      setError(`Image must be ${MAX_IMAGE_MB} MB or smaller.`)
      e.target.value = ''
      return
    }

    setError('')
    setImage(file)
  }

  const removeImage = () => {
    setImage(null)
    setImageUrl(null)
  }

  const handleSubmit = async (e) => {
    e.preventDefault()

    if (showLayout && totalRows > MAX_ROWS) {
      setError(`An event can have at most ${MAX_ROWS} rows in total (A to Z).`)
      return
    }

    setSaving(true)
    setError('')

    try {
      let finalImageUrl = imageUrl
      if (imageFile) {
        finalImageUrl = (await eventsApi.uploadImage(imageFile)).url
      }

      await onSubmit({
        ...form,
        categories: categories.map(({ key: _key, ...c }) => c),
        imageUrl: finalImageUrl,
        startsAt: new Date(form.startsAt).toISOString(), // local time -> UTC
      })
    } catch (err) {
      setError(getErrorMessage(err))
      setSaving(false)
    }
  }

  const shownImage = previewUrl ?? imageUrl

  return (
    <form className="form-card" onSubmit={handleSubmit}>
      <ErrorBox message={error} />

      <label>
        Title
        <input name="title" value={form.title} onChange={handleChange} required maxLength={150} />
      </label>

      <div className="image-field">
        <span className="field-label">Event image (optional)</span>

        {shownImage ? (
          <div className="image-preview">
            <img src={shownImage} alt="Event" />
            <button type="button" className="image-remove" onClick={removeImage}>
              Remove
            </button>
          </div>
        ) : (
          <label className="image-drop">
            <input type="file" accept={IMAGE_TYPES.join(',')} onChange={handleImageChange} hidden />
            <span className="image-drop-icon">🖼</span>
            <strong>Choose an image</strong>
            <span className="muted small">JPG, PNG or WEBP, up to {MAX_IMAGE_MB} MB. Shown on the event card.</span>
          </label>
        )}
      </div>

      <label>
        Description
        <textarea name="description" rows={3} value={form.description} onChange={handleChange} maxLength={1000} />
      </label>

      <div className="form-row two">
        <label>
          Venue
          <input name="venue" value={form.venue} onChange={handleChange} required maxLength={200} />
        </label>
        <label>
          Date and time
          <input name="startsAt" type="datetime-local" value={form.startsAt} onChange={handleChange} required />
        </label>
      </div>

      <div className="category-editor">
        <div className="category-editor-head">
          <span className="field-label">Seat categories</span>
          <span className="muted small">
            {showLayout ? 'First category is closest to the stage' : 'Rows are fixed after creation'}
          </span>
        </div>

        {categories.map((c, i) => (
          <div key={c.key} className={`category-row cat-${i}`}>
            <i className="category-dot" />
            <input
              aria-label="Category name"
              placeholder="Name"
              value={c.name}
              onChange={(e) => updateCategory(c.key, 'name', e.target.value)}
              required
              maxLength={40}
            />
            <div className="input-prefix">
              <span>₹</span>
              <input
                aria-label="Price"
                type="number"
                min={0}
                max={100000}
                value={c.price}
                onChange={(e) => updateCategory(c.key, 'price', Number(e.target.value))}
                required
              />
            </div>
            {showLayout ? (
              <div className="input-suffix">
                <input
                  aria-label="Rows"
                  type="number"
                  min={1}
                  max={MAX_ROWS}
                  value={c.rows}
                  onChange={(e) => updateCategory(c.key, 'rows', Number(e.target.value))}
                  required
                />
                <span>rows</span>
              </div>
            ) : (
              <span className="muted small category-rows">Rows {c.rows}</span>
            )}
            {showLayout && categories.length > 1 && (
              <button type="button" className="icon-btn" onClick={() => removeCategory(c.key)} aria-label="Remove">
                ✕
              </button>
            )}
          </div>
        ))}

        {showLayout && categories.length < MAX_CATEGORIES && (
          <button type="button" className="link-btn" onClick={addCategory}>
            + Add category
          </button>
        )}
      </div>

      {showLayout && (
        <label>
          Seats per row
          <input name="seatsPerRow" type="number" min={1} max={50} value={form.seatsPerRow} onChange={handleChange} />
        </label>
      )}

      <div className="info-strip">
        <span>
          <strong>{totalSeats}</strong> seats{showLayout && ` in ${totalRows} rows`}
        </span>
        <span>
          Max revenue <strong>{formatPrice(maxRevenue)}</strong>
        </span>
      </div>

      <button className="btn btn-block" type="submit" disabled={saving}>
        {saving ? savingLabel : submitLabel}
      </button>
    </form>
  )
}
