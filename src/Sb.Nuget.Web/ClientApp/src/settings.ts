import { reactive } from 'vue'
import { getConfig, toErrorMessage } from './api/client'
import type { UiConfig } from './api/types'

export interface AppSettings extends UiConfig {
  loaded: boolean
  error: string | null
}

const defaults: UiConfig = {
  title: 'Sb.Nuget',
  sourceName: 'Sb.Nuget',
  isReadOnlyMode: false,
  maxPackageSizeGiB: 0,
  statisticsEnabled: true,
  uiAuthEnabled: true,
}

export const settings = reactive<AppSettings>({
  ...defaults,
  loaded: false,
  error: null,
})

let pending: Promise<void> | null = null

export async function loadSettings(force = false): Promise<void> {
  if (settings.loaded && !force) {
    return
  }
  if (pending) {
    return pending
  }
  pending = (async () => {
    try {
      const config = await getConfig()
      Object.assign(settings, config, { loaded: true, error: null })
    } catch (error) {
      settings.error = toErrorMessage(error, 'Unable to load repository configuration.')
    } finally {
      pending = null
    }
  })()
  return pending
}
