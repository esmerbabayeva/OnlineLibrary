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
  /** Lets the request finish after the page is closed. */
  keepalive?: boolean
  /** Reports the sent share of a large upload, from 0 to 1. */
  onProgress?: (share: number) => void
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

async function send(path: string, { method = 'GET', body, signal, keepalive, onProgress }: RequestOptions): Promise<Response> {
  const headers: Record<string, string> = {}
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`
  const isForm = body instanceof FormData
  if (body !== undefined && !isForm) headers['Content-Type'] = 'application/json'

  if (isForm && onProgress) return sendForm(BASE + path, method, headers, body, onProgress)
  try {
    return await fetch(BASE + path, {
      method,
      headers,
      signal,
      keepalive,
      body: body === undefined ? undefined : isForm ? body : JSON.stringify(body),
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error
    throw new ApiError(0, 'network')
  }
}

/** Fetch cannot report how much of the body was sent. */
function sendForm(url: string, method: string, headers: Record<string, string>, body: FormData, onProgress: (share: number) => void) {
  return new Promise<Response>((resolve, reject) => {
    const request = new XMLHttpRequest()
    request.open(method, url)
    for (const [name, value] of Object.entries(headers)) request.setRequestHeader(name, value)
    request.upload.onprogress = (event) => event.lengthComputable && onProgress(event.loaded / event.total)
    request.onload = () => resolve(new Response(request.status === 204 ? null : request.responseText, { status: request.status }))
    request.onerror = () => reject(new ApiError(0, 'network'))
    request.send(body)
  })
}

async function read<T>(response: Response): Promise<T> {
  if (response.ok) return (response.status === 204 ? undefined : await response.json()) as T
  throw await toError(response)
}

async function toError(response: Response) {
  const problem = await response.json().catch(() => null)
  return new ApiError(response.status, problem?.errorCode ?? (response.status >= 500 ? 'server.error' : 'unknown'), problem?.errors)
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

async function renewToken() {
  try {
    await refreshSession()
  } catch (error) {
    if (!(error instanceof ApiError) || error.status !== 401) throw error
    accessToken = null
  }
  if (accessToken) return
  onSessionLost()
  throw new ApiError(401, 'auth.session_expired')
}

async function request(path: string, options: RequestOptions): Promise<Response> {
  // A large file must not be sent twice because the token ran out on the way.
  if (options.onProgress) await renewToken()

  const usedToken = accessToken
  const response = await send(path, options)
  if (response.status !== 401 || !usedToken) return response

  // Another request may have renewed the token while this one was in flight.
  if (accessToken === usedToken) await renewToken()
  return send(path, options)
}

export const api = async <T = void>(path: string, options: RequestOptions = {}): Promise<T> => read<T>(await request(path, options))

export async function download(path: string, signal?: AbortSignal): Promise<Blob> {
  const response = await request(path, { signal })
  if (!response.ok) throw await toError(response)
  return response.blob()
}

export const imageUrl = (folder: 'avatars' | 'covers' | 'author-photos', key: string) => `${BASE}/${folder}/${key}`

export const errorCode = (error: unknown) => (error instanceof ApiError ? error.code : 'unknown')
