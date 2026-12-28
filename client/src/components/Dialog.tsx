import { useEffect, useId, useRef, type ReactNode } from 'react'

interface Props { title: string; isLocked: boolean; onClose: () => void; children: ReactNode }

/** A locked dialog stays open until the running request ends. */
export function Dialog({ title, isLocked, onClose, children }: Props) {
  const ref = useRef<HTMLDialogElement>(null)
  const titleId = useId()

  useEffect(() => {
    const dialog = ref.current
    dialog?.showModal()
    return () => dialog?.close()
  }, [])

  return (
    <dialog ref={ref} className="dialog" aria-labelledby={titleId}
      onCancel={(event) => { event.preventDefault(); if (!isLocked) onClose() }}>
      <h2 id={titleId}>{title}</h2>
      {children}
    </dialog>
  )
}
