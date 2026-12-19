import { useEffect, useRef, useState } from 'react'
import jsQR from 'jsqr'

// Keeps the camera running while `cameraOn`, and calls onScan(text) when a QR code is seen.
// While `paused` (e.g. a result is on screen) frames are ignored but the camera stays on.
export default function useQrScanner(cameraOn, paused, onScan) {
  const videoRef = useRef(null)
  const canvasRef = useRef(null)
  const onScanRef = useRef(onScan)
  const pausedRef = useRef(paused)
  const [cameraError, setCameraError] = useState('')

  useEffect(() => {
    onScanRef.current = onScan
    pausedRef.current = paused
  }, [onScan, paused])

  useEffect(() => {
    if (!cameraOn) return

    let stream
    let frame
    let stopped = false

    const scan = () => {
      const video = videoRef.current
      const canvas = canvasRef.current

      if (!pausedRef.current && video && canvas && video.readyState === video.HAVE_ENOUGH_DATA) {
        canvas.width = video.videoWidth
        canvas.height = video.videoHeight
        const ctx = canvas.getContext('2d', { willReadFrequently: true })
        ctx.drawImage(video, 0, 0, canvas.width, canvas.height)

        const image = ctx.getImageData(0, 0, canvas.width, canvas.height)
        const code = jsQR(image.data, image.width, image.height, { inversionAttempts: 'dontInvert' })

        if (code?.data) {
          pausedRef.current = true
          onScanRef.current(code.data)
        }
      }

      if (!stopped) frame = requestAnimationFrame(scan)
    }

    navigator.mediaDevices
      ?.getUserMedia({ video: { facingMode: 'environment' } })
      .then((s) => {
        if (stopped) {
          s.getTracks().forEach((t) => t.stop())
          return
        }
        stream = s
        setCameraError('')
        videoRef.current.srcObject = s
        videoRef.current.play()
        frame = requestAnimationFrame(scan)
      })
      .catch(() => setCameraError('Camera not available. Allow camera access or type the code below.'))

    return () => {
      stopped = true
      cancelAnimationFrame(frame)
      stream?.getTracks().forEach((t) => t.stop())
    }
  }, [cameraOn])

  return { videoRef, canvasRef, cameraError }
}
