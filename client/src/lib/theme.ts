import { useSyncExternalStore } from 'react'

export type Theme = 'light' | 'dark'

const STORAGE_KEY = 'liber.theme'
const listeners = new Set<() => void>()

const read = () => document.documentElement.dataset.theme as Theme

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function setTheme(theme: Theme) {
  document.documentElement.dataset.theme = theme
  localStorage.setItem(STORAGE_KEY, theme)
  listeners.forEach((listener) => listener())
}

export const useTheme = () => useSyncExternalStore(subscribe, read)
