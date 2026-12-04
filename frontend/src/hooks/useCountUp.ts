import { useEffect, useState } from 'react'

const prefersReducedMotion = () =>
  typeof window !== 'undefined' && window.matchMedia('(prefers-reduced-motion: reduce)').matches

// Zählt beim Erscheinen sanft von 0 bis "target" hoch.
// Bei "Bewegung reduzieren" im Betriebssystem wird sofort der Endwert gezeigt.
export function useCountUp(target: number, durationMs = 700, delayMs = 0) {
  const [value, setValue] = useState(0)
  const skipAnimation = target === 0 || prefersReducedMotion()

  useEffect(() => {
    if (skipAnimation) return

    let frame = 0
    let start: number | null = null

    const step = (time: number) => {
      if (start === null) start = time + delayMs
      const progress = Math.min(Math.max((time - start) / durationMs, 0), 1)
      // Ease-out: am Ende langsamer
      setValue(Math.round(target * (1 - Math.pow(1 - progress, 3))))
      if (progress < 1) frame = requestAnimationFrame(step)
    }

    frame = requestAnimationFrame(step)
    return () => cancelAnimationFrame(frame)
  }, [target, durationMs, delayMs, skipAnimation])

  return skipAnimation ? target : value
}
