import { useEffect, useState } from 'react'

const secondsUntil = (time) => (time ? Math.max(0, Math.round((new Date(time) - Date.now()) / 1000)) : 0)

// seconds left until `endsAt`, updated every second
export default function useCountdown(endsAt) {
  const [secondsLeft, setSecondsLeft] = useState(() => secondsUntil(endsAt))

  useEffect(() => {
    const tick = () => setSecondsLeft(secondsUntil(endsAt))
    tick()
    const timer = setInterval(tick, 1000)
    return () => clearInterval(timer)
  }, [endsAt])

  return secondsLeft
}
