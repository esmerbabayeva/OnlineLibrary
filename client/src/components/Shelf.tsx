import { motion } from 'framer-motion'

type Band = 'double' | 'label' | 'plain' | 'dots'
interface Spine { width: number; height: number; color: string; band: Band; lean?: number }

const SPINES: Spine[] = [
  { width: 44, height: 212, color: 'garnet', band: 'double' },
  { width: 30, height: 184, color: 'sand', band: 'plain' },
  { width: 52, height: 232, color: 'pine', band: 'label' },
  { width: 34, height: 198, color: 'ink', band: 'dots' },
  { width: 40, height: 220, color: 'amber', band: 'double' },
  { width: 26, height: 176, color: 'garnet', band: 'plain' },
  { width: 48, height: 206, color: 'slate', band: 'label' },
  { width: 36, height: 226, color: 'sand', band: 'dots' },
  { width: 42, height: 190, color: 'pine', band: 'double', lean: -8 },
]

/** Decorative bookshelf. Real covers take its place on pages that list books. */
export function Shelf({ size = 'large' }: { size?: 'large' | 'small' }) {
  const spines = size === 'large' ? SPINES : SPINES.slice(0, 5)
  return (
    <div className={`shelf shelf-${size}`} aria-hidden>
      <div className="shelf-books">
        {spines.map((spine, index) => (
          <motion.span key={index} className={`spine spine-${spine.color} band-${spine.band}`}
            style={{ marginLeft: spine.lean ? 26 : 0, width: spine.width, height: spine.height, rotate: spine.lean ?? 0, originY: 1, originX: 0 }}
            initial={{ opacity: 0, y: 24 }} animate={{ opacity: 1, y: 0 }}
            transition={{ delay: index * 0.045, type: 'spring', stiffness: 260, damping: 24 }}
            whileHover={{ y: -14, transition: { type: 'spring', stiffness: 400, damping: 18 } }} />
        ))}
      </div>
      <div className="shelf-board" />
    </div>
  )
}
