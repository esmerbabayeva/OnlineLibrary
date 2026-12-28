import { AnimatePresence, motion } from 'framer-motion'
import { CircleAlert, CircleCheck } from 'lucide-react'
import { useCallback, useState, type ReactNode } from 'react'
import { ToastContext, type ToastKind } from './toast'

interface Toast { id: number; text: string; kind: ToastKind }

let nextId = 0

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([])

  const show = useCallback((text: string, kind: ToastKind = 'success') => {
    const id = ++nextId
    setToasts((current) => [...current.slice(-2), { id, text, kind }])
    setTimeout(() => setToasts((current) => current.filter((toast) => toast.id !== id)), 5000)
  }, [])

  return (
    <ToastContext value={show}>
      {children}
      <div className="toasts" role="status">
        <AnimatePresence>
          {toasts.map(({ id, text, kind }) => (
            <motion.div key={id} layout className={`toast toast-${kind}`}
              initial={{ opacity: 0, y: 16 }} animate={{ opacity: 1, y: 0 }} exit={{ opacity: 0, x: 24 }}>
              {kind === 'success' ? <CircleCheck size={20} aria-hidden /> : <CircleAlert size={20} aria-hidden />}
              {text}
            </motion.div>
          ))}
        </AnimatePresence>
      </div>
    </ToastContext>
  )
}
