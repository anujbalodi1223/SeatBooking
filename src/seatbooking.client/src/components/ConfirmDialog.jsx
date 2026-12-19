import { useEffect, useId, useRef } from 'react'
import { createPortal } from 'react-dom'

export default function ConfirmDialog({
  open,
  icon = '!',
  title,
  children,
  confirmLabel,
  cancelLabel = 'Go back',
  busy,
  busyLabel,
  onConfirm,
  onClose,
}) {
  const cancelRef = useRef(null)
  const titleId = useId()

  useEffect(() => {
    if (!open) return

    cancelRef.current?.focus()

    const handleKey = (e) => {
      if (e.key === 'Escape' && !busy) onClose()
    }
    document.addEventListener('keydown', handleKey)
    document.body.style.overflow = 'hidden'

    return () => {
      document.removeEventListener('keydown', handleKey)
      document.body.style.overflow = ''
    }
  }, [open, busy, onClose])

  if (!open) return null

  // rendered into <body> so it isn't clipped or stacked under the page's own layout
  return createPortal(
    <div className="dialog-backdrop" onClick={() => !busy && onClose()}>
      <div
        className="dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        onClick={(e) => e.stopPropagation()}
      >
        <div className="dialog-icon">{icon}</div>
        <h2 id={titleId}>{title}</h2>
        <div className="dialog-body">{children}</div>

        <div className="dialog-actions">
          <button ref={cancelRef} type="button" className="btn btn-outline" onClick={onClose} disabled={busy}>
            {cancelLabel}
          </button>
          <button type="button" className="btn btn-danger" onClick={onConfirm} disabled={busy}>
            {busy ? busyLabel : confirmLabel}
          </button>
        </div>
      </div>
    </div>,
    document.body,
  )
}
