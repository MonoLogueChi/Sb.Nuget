<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { ApiError, getStatistics, toErrorMessage } from '../api/client'
import type { UiStatistics } from '../api/types'
import { loadSettings, settings } from '../settings'
import { formatNumber } from '../utils/format'

const stats = ref<UiStatistics | null>(null)
const loading = ref(false)
const error = ref<string | null>(null)

async function load(): Promise<void> {
  await loadSettings()
  if (!settings.loaded || !settings.statisticsEnabled) {
    return
  }

  loading.value = true
  error.value = null
  try {
    stats.value = await getStatistics()
  } catch (err) {
    if (err instanceof ApiError && err.status === 401) {
      return
    }
    error.value = toErrorMessage(err, 'Unable to load statistics.')
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  void load()
})
</script>

<template>
  <section class="page">
    <div class="page-header">
      <h1>Statistics</h1>
      <p class="page-subtitle">Repository totals and service information.</p>
    </div>

    <p v-if="!settings.loaded && !settings.error" class="status-line" role="status">
      <span class="spinner" aria-hidden="true"></span>Loading statistics…
    </p>

    <div v-else-if="settings.error" class="alert alert-error" role="alert">
      <p>{{ settings.error }}</p>
      <button type="button" class="btn btn-secondary btn-sm" @click="load">Retry</button>
    </div>

    <div v-else-if="!settings.statisticsEnabled" class="alert alert-warning" role="status">
      <strong>Statistics are disabled.</strong>
      <span>This repository does not expose statistics.</span>
    </div>

    <p v-else-if="loading" class="status-line" role="status">
      <span class="spinner" aria-hidden="true"></span>Loading statistics…
    </p>

    <div v-else-if="error" class="alert alert-error" role="alert">
      <p>{{ error }}</p>
      <button type="button" class="btn btn-secondary btn-sm" @click="load">Retry</button>
    </div>

    <template v-else-if="stats">
      <div class="stats-grid">
        <div class="stat-card">
          <span class="stat-label">Application version</span>
          <span class="stat-value stat-value-text">{{ stats.appVersion }}</span>
        </div>
        <div class="stat-card">
          <span class="stat-label">Packages</span>
          <span class="stat-value">{{ formatNumber(stats.totalPackages) }}</span>
        </div>
        <div class="stat-card">
          <span class="stat-label">Versions</span>
          <span class="stat-value">{{ formatNumber(stats.totalVersions) }}</span>
        </div>
      </div>

      <section class="card content-card">
        <h2>Services</h2>
        <ul v-if="stats.services.length" class="chip-row" role="list">
          <li v-for="service in stats.services" :key="service" class="chip">{{ service }}</li>
        </ul>
        <p v-else class="muted">No services are configured.</p>
      </section>
    </template>
  </section>
</template>
