import { useCallback, useState } from 'react'
import { adminApi, getErrorMessage } from '../api/client'
import useQrScanner from '../hooks/useQrScanner'
import { formatDateTime } from '../utils'

export default function CheckInPage() {
  const [result, setResult] = useState(null)
  const [checking, setChecking] = useState(false)
  const [code, setCode] = useState('')
  const [cameraOn, setCameraOn] = useState(false)

  const checkIn = useCallback(async (value) => {
    if (!value.trim()) return

    setChecking(true)
    try {
      const res = await adminApi.checkIn(value)
      setResult({ type: res.alreadyCheckedIn ? 'used' : 'ok', booking: res.booking })
    } catch (err) {
      setResult({ type: 'error', message: getErrorMessage(err) })
    } finally {
      setChecking(false)
      setCode('')
    }
  }, [])

  const scanning = cameraOn && !result && !checking
  const { videoRef, canvasRef, cameraError } = useQrScanner(cameraOn, !scanning, checkIn)

  const handleSubmit = (e) => {
    e.preventDefault()
    checkIn(code)
  }

  return (
    <div className="checkin-page">
      <h1>Entry check-in</h1>
      <p className="muted">Scan the QR code on a guest's ticket. Each ticket can be used once.</p>

      <div className="scanner">
        {cameraOn ? (
          <>
            <video ref={videoRef} muted playsInline className={scanning ? '' : 'paused'} />
            <canvas ref={canvasRef} hidden />
            {scanning && <div className="scan-frame" />}
            {cameraError && <p className="scanner-msg">{cameraError}</p>}
          </>
        ) : (
          <button type="button" className="btn" onClick={() => setCameraOn(true)}>
            📷 Start camera
          </button>
        )}
      </div>

      {result && (
        <div className={`checkin-result checkin-${result.type}`}>
          <div className="checkin-icon">{result.type === 'ok' ? '✓' : result.type === 'used' ? '!' : '✕'}</div>
          <div className="checkin-body">
            {result.type === 'error' ? (
              <>
                <h2>Not allowed in</h2>
                <p>{result.message}</p>
              </>
            ) : (
              <>
                <h2>
                  {result.type === 'ok'
                    ? 'Welcome in!'
                    : `Already checked in at ${formatDateTime(result.booking.checkedInAt)}`}
                </h2>
                <p>
                  <strong>{result.booking.customerName}</strong> · {result.booking.eventTitle}
                </p>
                <p>
                  Seats <strong>{result.booking.seats.join(', ')}</strong> · {result.booking.reference}
                </p>
              </>
            )}
          </div>
          <button type="button" className="btn btn-outline" onClick={() => setResult(null)}>
            Next guest
          </button>
        </div>
      )}

      <form className="toolbar checkin-manual" onSubmit={handleSubmit}>
        <input
          className="search-input"
          placeholder="Or type the ticket code, e.g. SB.BK-1A2B3C.…"
          value={code}
          onChange={(e) => setCode(e.target.value)}
        />
        <button className="btn" type="submit" disabled={checking || !code.trim()}>
          {checking ? 'Checking...' : 'Check in'}
        </button>
      </form>
    </div>
  )
}
