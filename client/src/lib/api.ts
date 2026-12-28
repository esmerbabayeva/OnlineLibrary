export type Role = 'User' | 'Manager' | 'Admin'

export interface User {
  id: string
  email: string
  fullName: string
  avatarKey: string | null
  role: Role
  preferredLanguage: 'az' | 'en'
}

export interface AuthResponse {
  accessToken: string
  expiresUtc: string
  user: User
}

export interface Paged<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export class ApiError extends Error {
  readonly status: number
  readonly code: string
  readonly fields: Record<string, string[]>

  constructor(status: number, code: string, fields: Record<string, string[]> = {}) {
    super(code)
    this.status = status
    this.code = code
    this.fields = fields
  }
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  signal?: AbortSignal
}

const BASE = '/api/v1'

let accessToken: string | null = null
let refreshing: Promise<AuthResponse | null> | null = null
let onSessionLost: () => void = () => {}

export function setAccessToken(token: string | null) {
  accessToken = token
}

export function setSessionLostHandler(handler: () => void) {
  onSessionLost = handler
}

async function send(path: string, { method = 'GET', body, signal }: RequestOptions): Promise<Response> {
  const headers: Record<string, string> = {}
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`
  const isForm = body instanceof FormData
  if (body !== undefined && !isForm) headers['Content-Type'] = 'application/json'

  try {
    return await fetch(BASE + path, {
      method,
      headers,
      signal,
      body: body === undefined ? undefined : isForm ? body : JSON.stringify(body),
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error
    throw new ApiError(0, 'network')
  }
}

async function read<T>(response: Response): Promise<T> {
  if (response.ok) return (response.status === 204 ? undefined : await response.json()) as T
  const problem = await response.json().catch(() => null)
  throw new ApiError(response.status, problem?.errorCode ?? (response.status >= 500 ? 'server.error' : 'unknown'), problem?.errors)
}

/** Exchanges the HttpOnly cookie for a new access token. Simultaneous callers share one request. */
export function refreshSession(): Promise<AuthResponse | null> {
  refreshing ??= (async () => {
    const session = await read<AuthResponse | undefined>(await send('/auth/refresh', { method: 'POST' }))
    accessToken = session?.accessToken ?? null
    return session ?? null
  })().finally(() => {
    refreshing = null
  })
  return refreshing
}

export async function api<T = void>(path: string, options: RequestOptions = {}): Promise<T> {
  const usedToken = accessToken
  const response = await send(path, options)
  if (response.status !== 401 || !usedToken) return read<T>(response)

  // Another request may have renewed the token while this one was in flight.
  if (accessToken === usedToken) {
    try {
      await refreshSession()
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 401) throw error
      accessToken = null
    }
  }
  if (!accessToken) {
    onSessionLost()
    throw new ApiError(401, 'auth.session_expired')
  }
  return read<T>(await send(path, options))
}

export const imageUrl = (folder: 'avatars' | 'covers' | 'author-photos', key: string) => `${BASE}/${folder}/${key}`

export const errorCode = (error: unknown) => (error instanceof ApiError ? error.code : 'unknown')
