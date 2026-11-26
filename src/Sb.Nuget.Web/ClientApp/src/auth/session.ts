import { computed, ref } from 'vue'
import { ApiError, getMe, login as loginRequest, logout as logoutRequest } from '../api/client'
import type { AuthUser } from '../api/types'

const user = ref<AuthUser | null>(null)
const loaded = ref(false)
let pending: Promise<boolean> | null = null

export const currentUser = user
export const sessionLoaded = loaded
export const isAuthenticated = computed(() => user.value !== null)

async function loadCurrentUser(): Promise<boolean> {
  try {
    user.value = await getMe()
    loaded.value = true
    return true
  } catch (error) {
    user.value = null
    if (error instanceof ApiError && error.status === 401) {
      loaded.value = true
    }
    return false
  }
}

export async function ensureSession(): Promise<boolean> {
  if (loaded.value) {
    return user.value !== null
  }
  if (!pending) {
    pending = loadCurrentUser().finally(() => {
      pending = null
    })
  }
  return pending
}

export async function signIn(username: string, password: string): Promise<void> {
  const me = await loginRequest({ username, password })
  user.value = me
  loaded.value = true
}

export async function signOut(): Promise<void> {
  try {
    await logoutRequest()
  } catch {
    // Signing out locally still matters when the server call fails.
  } finally {
    clearSession()
  }
}

export function clearSession(): void {
  user.value = null
  loaded.value = true
}
