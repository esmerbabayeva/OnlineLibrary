import { createContext, use } from 'react'

export type ToastKind = 'success' | 'error'

export const ToastContext = createContext<(text: string, kind?: ToastKind) => void>(() => {})

export const useToast = () => use(ToastContext)
