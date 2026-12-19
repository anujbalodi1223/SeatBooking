import { forwardRef, memo, useImperativeHandle, useLayoutEffect, useMemo, useRef } from 'react'

const Seat = memo(function Seat({ seat, colorIndex, isSelected, onToggle }) {
  const isTaken = seat.status !== 'Available'
  const className = `seat cat-${colorIndex} ${isTaken ? 'seat-booked' : ''} ${isSelected ? 'seat-selected' : ''}`
  const title = seat.status === 'Held' ? `${seat.label} - on hold` : isTaken ? `${seat.label} - booked` : seat.label

  return (
    <button
      type="button"
      className={className}
      disabled={isTaken}
      onClick={() => onToggle(seat)}
      title={title}
      data-seat-id={seat.id}
    >
      {seat.number}
    </button>
  )
})

const SeatMap = forwardRef(function SeatMap({ seats, categories, selectedIds, onToggle }, ref) {
  const scrollRef = useRef(null)

  const rows = useMemo(() => {
    return seats.reduce((acc, seat) => {
      ;(acc[seat.row] ||= []).push(seat)
      return acc
    }, {})
  }, [seats])

  const seatsPerRow = Object.values(rows)[0]?.length ?? 0

  const colorOf = useMemo(() => Object.fromEntries(categories.map((c, i) => [c.id, i])), [categories])

  // wide layouts overflow: start scrolled to the middle (in front of the stage).
  // layout effect so the user never sees the map jump from the left edge.
  useLayoutEffect(() => {
    const el = scrollRef.current
    if (el) el.scrollLeft = (el.scrollWidth - el.clientWidth) / 2
  }, [seatsPerRow])

  useImperativeHandle(
    ref,
    () => ({
      highlightSeats(ids) {
        const buttons = ids
          .map((id) => scrollRef.current?.querySelector(`[data-seat-id="${id}"]`))
          .filter(Boolean)

        buttons[0]?.scrollIntoView({ behavior: 'smooth', block: 'center', inline: 'center' })

        buttons.forEach((btn) => {
          btn.classList.remove('seat-flash')
          void btn.offsetWidth // restart the animation if it's already running
          btn.classList.add('seat-flash')
          setTimeout(() => btn.classList.remove('seat-flash'), 2000)
        })
      },
    }),
    [],
  )

  return (
    <div className="seat-map">
      <div className="stage">STAGE</div>

      <div className="seat-scroll" ref={scrollRef}>
        <div className="seat-rows">
          {Object.entries(rows).map(([row, rowSeats]) => (
            <div key={row} className="seat-row">
              <span className="row-label">{row}</span>
              {rowSeats.map((seat) => (
                <Seat
                  key={seat.id}
                  seat={seat}
                  colorIndex={colorOf[seat.categoryId]}
                  isSelected={selectedIds.includes(seat.id)}
                  onToggle={onToggle}
                />
              ))}
              <span className="row-label">{row}</span>
            </div>
          ))}
        </div>
      </div>

      <div className="legend">
        {categories.map((c, i) => (
          <span key={c.id}>
            <i className={`seat seat-mini cat-${i}`} /> {c.name}
          </span>
        ))}
        <span>
          <i className="seat seat-mini seat-selected" /> Selected
        </span>
        <span>
          <i className="seat seat-mini seat-booked" /> Taken
        </span>
      </div>
    </div>
  )
})

export default SeatMap
