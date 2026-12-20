import { useEffect, useState } from 'react'

const SHOW_MS = 3200
const FADE_MS = 500
const ROWS = [6, 8, 10, 12]

// Full screen intro shown every time the app is opened or refreshed, like a streaming app.
// Click anywhere to skip it.
export default function IntroScreen({ onDone }) {
  const [leaving, setLeaving] = useState(false)

  useEffect(() => {
    if (!leaving) {
      const timer = setTimeout(() => setLeaving(true), SHOW_MS)
      return () => clearTimeout(timer)
    }
    const timer = setTimeout(onDone, FADE_MS)
    return () => clearTimeout(timer)
  }, [leaving, onDone])

  return (
    <div
      className={`intro${leaving ? ' intro-leaving' : ''}`}
      onClick={() => setLeaving(true)}
      role="presentation"
      aria-label="SeatBooking"
    >
      <div className="intro-stage" />

      <div className="intro-seats" aria-hidden="true">
        {ROWS.map((count, row) => (
          <div className="intro-row" key={row}>
            {Array.from({ length: count }, (_, i) => (
              <span
                key={i}
                className={(row === 2 && (i === 4 || i === 5)) ? 'intro-seat picked' : 'intro-seat'}
                style={{ animationDelay: `${200 + row * 140 + Math.abs(i - count / 2) * 30}ms` }}
              />
            ))}
          </div>
        ))}
      </div>

      <h1 className="intro-title">
        {'SeatBooking'.split('').map((letter, i) => (
          <span key={i} style={{ animationDelay: `${900 + i * 45}ms` }}>
            {letter}
          </span>
        ))}
      </h1>
      <p className="intro-tagline">Your seat. Your show. Booked in seconds.</p>
    </div>
  )
}
