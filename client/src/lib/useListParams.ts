import { useCallback } from 'react'
import { useSearchParams } from 'react-router'

/** Keeps search, filters, sorting and the page number in the address, so a list can be shared and reopened. */
export function useListParams() {
  const [params, setParams] = useSearchParams()

  const change = useCallback((changes: Record<string, string>, replace = false) => {
    setParams((current) => {
      const next = new URLSearchParams(current)
      if (!('page' in changes)) next.delete('page')
      for (const [name, value] of Object.entries(changes)) {
        if (value) next.set(name, value)
        else next.delete(name)
      }
      return next
    }, { replace })
  }, [setParams])

  const search = useCallback((value: string) => change({ search: value }, true), [change])

  return { get: (name: string) => params.get(name) ?? '', query: params.toString(), change, search, clear: () => setParams({}) }
}
