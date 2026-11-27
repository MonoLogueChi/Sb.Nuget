import type {
  AuthUser,
  UiAdminBatchResult,
  UiAdminPackageKey,
  UiAdminPackageResponse,
  UiConfig,
  UiLoginRequest,
  UiPackageDetail,
  UiPackageSearchResult,
  UiStatistics,
  UiUploadResponse,
  UiUploadResult,
} from './types'

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

type QueryValue = string | number | boolean | null | undefined

export interface ApiRequestInit extends RequestInit {
  query?: Record<string, QueryValue>
  skipUnauthorizedHandler?: boolean
}

export interface UploadProgress {
  loaded: number
  total: number
  percent: number
}

const base = import.meta.env.BASE_URL
const basePath = base.endsWith('/') ? base.slice(0, -1) : base

let unauthorizedHandler: (() => void) | null = null

export function setUnauthorizedHandler(handler: () => void): void {
  unauthorizedHandler = handler
}

function notifyUnauthorized(): void {
  if (unauthorizedHandler) {
    unauthorizedHandler()
  }
}

export function apiUrl(path: string): string {
  const normalized = path.startsWith('/') ? path : `/${path}`
  return `${basePath}${normalized}`
}

export function toErrorMessage(error: unknown, fallback = 'Something went wrong. Please try again.'): string {
  if (error instanceof ApiError) {
    return error.message
  }
  if (error instanceof Error && error.message) {
    return error.message
  }
  return fallback
}

function pickMessage(payload: unknown): string | null {
  if (!payload || typeof payload !== 'object') {
    return null
  }
  const record = payload as Record<string, unknown>
  for (const key of ['message', 'detail', 'title']) {
    const value = record[key]
    if (typeof value === 'string' && value.trim()) {
      return value.trim()
    }
  }
  const errors = record.errors
  if (errors && typeof errors === 'object') {
    const first = Object.values(errors as Record<string, unknown>)[0]
    if (Array.isArray(first) && typeof first[0] === 'string') {
      return first[0]
    }
    if (typeof first === 'string') {
      return first
    }
  }
  return null
}

async function readErrorMessage(response: Response): Promise<string> {
  try {
    const contentType = response.headers.get('content-type') ?? ''
    if (contentType.includes('application/json')) {
      const payload: unknown = await response.json()
      return pickMessage(payload) ?? `Request failed (HTTP ${response.status}).`
    }
    const text = (await response.text()).trim()
    if (text && text.length <= 300) {
      return text
    }
  } catch {
    // Fall through to the generic message.
  }
  return `Request failed (HTTP ${response.status}).`
}

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS'])

export async function apiRequest<T>(path: string, init: ApiRequestInit = {}): Promise<T> {
  const { query, skipUnauthorizedHandler = false, ...rest } = init
  let url = apiUrl(path)
  if (query) {
    const params = new URLSearchParams()
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== null && value !== '') {
        params.set(key, String(value))
      }
    }
    const search = params.toString()
    if (search) {
      url += `${url.includes('?') ? '&' : '?'}${search}`
    }
  }

  const method = (rest.method ?? 'GET').toUpperCase()
  const headers = new Headers(rest.headers)
  headers.set('Accept', 'application/json')
  if (rest.body && !(rest.body instanceof FormData) && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }
  if (!SAFE_METHODS.has(method)) {
    headers.set('X-Requested-With', 'XMLHttpRequest')
  }

  let response: Response
  try {
    response = await fetch(url, { ...rest, method, headers, credentials: 'include' })
  } catch {
    throw new ApiError(0, 'Network error. Please check your connection and try again.')
  }

  if (response.status === 401) {
    if (!skipUnauthorizedHandler) {
      notifyUnauthorized()
    }
    throw new ApiError(401, 'Your session has expired. Please sign in again.')
  }

  if (!response.ok) {
    throw new ApiError(response.status, await readErrorMessage(response))
  }

  if (response.status === 204) {
    return undefined as T
  }

  const contentType = response.headers.get('content-type') ?? ''
  if (contentType.includes('application/json')) {
    return (await response.json()) as T
  }
  return (await response.text()) as unknown as T
}

export async function login(credentials: UiLoginRequest): Promise<AuthUser> {
  try {
    return await apiRequest<AuthUser>('/api/ui/auth/login', {
      method: 'POST',
      body: JSON.stringify(credentials),
      skipUnauthorizedHandler: true,
    })
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      throw new ApiError(401, 'Invalid username or password.')
    }
    if (error instanceof ApiError && error.status === 429) {
      throw new ApiError(429, 'Too many sign-in attempts. Please wait a moment and try again.')
    }
    throw error
  }
}

export async function logout(): Promise<void> {
  await apiRequest<void>('/api/ui/auth/logout', {
    method: 'POST',
    skipUnauthorizedHandler: true,
  })
}

export async function getMe(): Promise<AuthUser> {
  return await apiRequest<AuthUser>('/api/ui/auth/me', { skipUnauthorizedHandler: true })
}

export async function getConfig(): Promise<UiConfig> {
  return await apiRequest<UiConfig>('/api/ui/config')
}

export interface SearchPackagesParams {
  q?: string
  skip?: number
  take?: number
  prerelease?: boolean
  packageType?: string
  framework?: string
}

export async function searchPackages(params: SearchPackagesParams): Promise<UiPackageSearchResult> {
  return await apiRequest<UiPackageSearchResult>('/api/ui/packages', {
    query: {
      q: params.q,
      skip: params.skip ?? 0,
      take: params.take ?? 20,
      prerelease: params.prerelease ?? true,
      packageType: params.packageType,
      framework: params.framework,
    },
  })
}

export async function getPackage(id: string, version?: string): Promise<UiPackageDetail> {
  const encodedId = encodeURIComponent(id)
  const path = version
    ? `/api/ui/packages/${encodedId}/${encodeURIComponent(version)}`
    : `/api/ui/packages/${encodedId}`
  return await apiRequest<UiPackageDetail>(path)
}

export async function getStatistics(): Promise<UiStatistics> {
  return await apiRequest<UiStatistics>('/api/ui/statistics')
}

export interface AdminSearchParams {
  q?: string
  listed?: boolean | null
  skip?: number
  take?: number
}

export async function getAdminPackages(
  params: AdminSearchParams,
): Promise<UiAdminPackageResponse> {
  return await apiRequest<UiAdminPackageResponse>('/api/ui/admin/packages', {
    query: {
      q: params.q,
      listed: params.listed === null || params.listed === undefined ? undefined : params.listed,
      skip: params.skip ?? 0,
      take: params.take ?? 50,
    },
  })
}

export async function setAdminPackagesListed(
  packages: UiAdminPackageKey[],
  listed: boolean,
): Promise<UiAdminBatchResult> {
  return await apiRequest<UiAdminBatchResult>(
    `/api/ui/admin/packages/${listed ? 'list' : 'unlist'}`,
    {
      method: 'POST',
      body: JSON.stringify({ packages }),
    },
  )
}

export function uploadPackages(
  files: File[],
  onProgress?: (progress: UploadProgress) => void,
): Promise<UiUploadResult[]> {
  return new Promise<UiUploadResult[]>((resolve, reject) => {
    const xhr = new XMLHttpRequest()
    xhr.open('POST', apiUrl('/api/ui/packages'))
    xhr.withCredentials = true
    xhr.setRequestHeader('Accept', 'application/json')
    xhr.setRequestHeader('X-Requested-With', 'XMLHttpRequest')

    xhr.upload.onprogress = (event: ProgressEvent) => {
      if (event.lengthComputable && onProgress) {
        onProgress({
          loaded: event.loaded,
          total: event.total,
          percent: event.total > 0 ? Math.round((event.loaded / event.total) * 100) : 0,
        })
      }
    }

    xhr.onload = () => {
      const status = xhr.status
      let payload: unknown = null
      if (xhr.responseText) {
        try {
          payload = JSON.parse(xhr.responseText) as unknown
        } catch {
          payload = null
        }
      }

      if (status === 401) {
        notifyUnauthorized()
        reject(new ApiError(401, 'Your session has expired. Please sign in again.'))
        return
      }

      if (status >= 200 && status < 300) {
        const results = (payload as UiUploadResponse | null)?.results
        if (!Array.isArray(results)) {
          reject(new ApiError(status, 'The server returned an unexpected response.'))
          return
        }
        if (onProgress) {
          onProgress({ loaded: 1, total: 1, percent: 100 })
        }
        resolve(results)
        return
      }

      const message = pickMessage(payload)
      if (status === 403) {
        reject(
          new ApiError(
            403,
            message ?? 'Uploads are disabled because the repository is in read-only mode.',
          ),
        )
        return
      }
      if (status === 413) {
        reject(new ApiError(413, message ?? 'The selected files exceed the upload size limit.'))
        return
      }
      if (status === 429) {
        reject(new ApiError(429, message ?? 'Too many uploads. Please wait a moment and try again.'))
        return
      }
      reject(new ApiError(status, message ?? `Upload failed (HTTP ${status}).`))
    }

    xhr.onerror = () => {
      reject(new ApiError(0, 'Network error while uploading. Please try again.'))
    }

    const form = new FormData()
    for (const file of files) {
      form.append('files', file, file.name)
    }
    xhr.send(form)
  })
}
