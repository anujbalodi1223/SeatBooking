import { useState } from 'react'

export default function EventImage({ src, alt = '', className = '' }) {
  const [failedSrc, setFailedSrc] = useState(null)

  if (!src || failedSrc === src) return null

  return <img src={src} alt={alt} className={className} loading="lazy" onError={() => setFailedSrc(src)} />
}
