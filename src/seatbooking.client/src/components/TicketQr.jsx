import { useEffect, useState } from 'react'
import QRCode from 'qrcode'

export default function TicketQr({ code, size = 168 }) {
  const [src, setSrc] = useState(null)

  useEffect(() => {
    let active = true
    QRCode.toDataURL(code, { width: size * 2, margin: 1, errorCorrectionLevel: 'M' })
      .then((url) => active && setSrc(url))
      .catch(() => active && setSrc(null))
    return () => {
      active = false
    }
  }, [code, size])

  if (!src) return <div className="ticket-qr" style={{ width: size, height: size }} />

  return <img className="ticket-qr" src={src} width={size} height={size} alt="Ticket QR code" />
}
