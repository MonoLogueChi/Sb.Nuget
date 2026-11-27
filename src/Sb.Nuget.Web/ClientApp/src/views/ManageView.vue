<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import {
  ApiError,
  getAdminPackages,
  setAdminPackagesListed,
  toErrorMessage,
} from '../api/client'
import type { UiAdminPackage, UiAdminPackageKey } from '../api/types'
import Pagination from '../components/Pagination.vue'
import { loadSettings, settings } from '../settings'
import { formatDate, formatNumber } from '../utils/format'

const PAGE_SIZE = 50

const items = ref<UiAdminPackage[]>([])
const totalHits = ref(0)
const page = ref(1)
const query = ref('')
const searchInput = ref('')
const listedFilter = ref<'all' | 'listed' | 'unlisted'>('all')
const selectedKeys = ref<Set<string>>(new Set())
const loading = ref(false)
const busy = ref(false)
const error = ref<string | null>(null)
const notice = ref<string | null>(null)
let requestId = 0

const pageCount = computed(() =>
  Math.max(1, Math.ceil(totalHits.value / PAGE_SIZE)),
)
const readOnly = computed(() => settings.isReadOnlyMode)
const selectedCount = computed(() => selectedKeys.value.size)
const allVisibleSelected = computed(
  () => items.value.length > 0 && items.value.every((item) => isSelected(item)),
)
const selectedPackages = computed<UiAdminPackageKey[]>(() =>
  items.value
    .filter((item) => isSelected(item))
    .map((item) => ({ id: item.id, version: item.version })),
)

function keyOf(item: UiAdminPackage): string {
  return `${item.id}\u0000${item.version}`
}

function isSelected(item: UiAdminPackage): boolean {
  return selectedKeys.value.has(keyOf(item))
}

function toggle(item: UiAdminPackage): void {
  const next = new Set(selectedKeys.value)
  const key = keyOf(item)
  if (next.has(key)) {
    next.delete(key)
  } else {
    next.add(key)
  }
  selectedKeys.value = next
}

function toggleAllVisible(): void {
  const next = new Set(selectedKeys.value)
  const select = !allVisibleSelected.value
  for (const item of items.value) {
    const key = keyOf(item)
    if (select) {
      next.add(key)
    } else {
      next.delete(key)
    }
  }
  selectedKeys.value = next
}

async function load(): Promise<void> {
  const currentRequest = ++requestId
  loading.value = true
  error.value = null
  try {
    const result = await getAdminPackages({
      q: query.value || undefined,
      listed:
        listedFilter.value === 'all' ? undefined : listedFilter.value === 'listed',
      skip: (page.value - 1) * PAGE_SIZE,
      take: PAGE_SIZE,
    })
    if (currentRequest !== requestId) {
      return
    }
    items.value = result.data ?? []
    totalHits.value = result.totalHits ?? 0
    selectedKeys.value = new Set()
    if (page.value > pageCount.value) {
      page.value = pageCount.value
      await load()
    }
  } catch (err) {
    if (currentRequest !== requestId) {
      return
    }
    if (err instanceof ApiError && err.status === 401) {
      return
    }
    items.value = []
    totalHits.value = 0
    error.value = toErrorMessage(err, 'Unable to load packages.')
  } finally {
    if (currentRequest === requestId) {
      loading.value = false
    }
  }
}

async function updateListed(listed: boolean): Promise<void> {
  if (busy.value || readOnly.value || selectedPackages.value.length === 0) {
    return
  }

  if (!listed) {
    const confirmed = window.confirm(
      `Unlist ${selectedPackages.value.length} selected package version(s)?`,
    )
    if (!confirmed) {
      return
    }
  }

  busy.value = true
  error.value = null
  notice.value = null
  try {
    const result = await setAdminPackagesListed(selectedPackages.value, listed)
    notice.value = `${listed ? 'Listed' : 'Unlisted'} ${result.succeeded} package version(s).`
    if (result.failed > 0) {
      error.value = `${result.failed} package version(s) could not be updated. ${result.failures.join(' ')}`
    }
    await load()
  } catch (err) {
    if (err instanceof ApiError && err.status === 401) {
      return
    }
    error.value = toErrorMessage(err, 'Unable to update package state.')
  } finally {
    busy.value = false
  }
}

function submitSearch(): void {
  query.value = searchInput.value.trim()
  page.value = 1
  void load()
}

function changeFilter(): void {
  page.value = 1
  void load()
}

function changePage(nextPage: number): void {
  page.value = nextPage
  void load()
}

onMounted(() => {
  void loadSettings()
  void load()
})
</script>

<template>
  <section class="page manage-page">
    <div class="page-header">
      <h1>Manage packages</h1>
      <p class="page-subtitle">
        List or unlist individual package versions. Unlisted versions are hidden from
        package search but remain downloadable.
      </p>
    </div>

    <div v-if="settings.loaded && readOnly" class="alert alert-warning">
      <p>Read-only mode is enabled. Package versions cannot be listed or unlisted.</p>
    </div>

    <form class="search-form" role="search" @submit.prevent="submitSearch">
      <label class="visually-hidden" for="manage-search">Search packages</label>
      <input
        id="manage-search"
        v-model="searchInput"
        class="search-input"
        type="search"
        placeholder="Search by package ID"
        autocomplete="off"
        spellcheck="false"
      />
      <button type="submit" class="btn btn-primary">Search</button>
    </form>

    <div class="manage-toolbar">
      <label class="checkbox-field">
        <input
          type="checkbox"
          :checked="allVisibleSelected"
          :disabled="!items.length"
          @change="toggleAllVisible"
        />
        <span>Select page</span>
      </label>

      <label class="manage-filter">
        <span>Status</span>
        <select v-model="listedFilter" @change="changeFilter">
          <option value="all">All</option>
          <option value="listed">Listed</option>
          <option value="unlisted">Unlisted</option>
        </select>
      </label>

      <div class="manage-actions">
        <span class="manage-selected">{{ selectedCount }} selected</span>
        <button
          type="button"
          class="btn btn-secondary btn-sm"
          :disabled="!selectedCount || busy || readOnly"
          @click="updateListed(true)"
        >
          List selected
        </button>
        <button
          type="button"
          class="btn btn-secondary btn-sm"
          :disabled="!selectedCount || busy || readOnly"
          @click="updateListed(false)"
        >
          Unlist selected
        </button>
      </div>
    </div>

    <div v-if="notice" class="alert alert-success" role="status">
      <p>{{ notice }}</p>
    </div>
    <div v-if="error" class="alert alert-error" role="alert">
      <p>{{ error }}</p>
      <button type="button" class="btn btn-secondary btn-sm" @click="load">Retry</button>
    </div>

    <p v-if="loading" class="status-line" role="status">
      <span class="spinner" aria-hidden="true"></span>Loading packages…
    </p>

    <div v-else-if="items.length" class="table-scroll">
      <table class="data-table manage-table">
        <thead>
          <tr>
            <th scope="col" class="manage-checkbox-cell">
              <span class="visually-hidden">Select</span>
            </th>
            <th scope="col">Package</th>
            <th scope="col">Version</th>
            <th scope="col">Status</th>
            <th scope="col">Downloads</th>
            <th scope="col">Published</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="item in items" :key="`${item.id}@${item.version}`">
            <td class="manage-checkbox-cell">
              <input
                type="checkbox"
                :checked="isSelected(item)"
                :aria-label="`Select ${item.id} ${item.version}`"
                @change="toggle(item)"
              />
            </td>
            <td>
              <RouterLink
                :to="{ name: 'package', params: { id: item.id, version: item.version } }"
              >
                {{ item.id }}
              </RouterLink>
            </td>
            <td class="manage-version">
              {{ item.version }}
              <span v-if="item.isPrerelease" class="badge badge-prerelease badge-xs">
                pre
              </span>
            </td>
            <td>
              <span :class="item.listed ? 'badge badge-success' : 'badge badge-warning'">
                {{ item.listed ? 'Listed' : 'Unlisted' }}
              </span>
            </td>
            <td>{{ formatNumber(item.downloads) }}</td>
            <td>{{ formatDate(item.published) }}</td>
          </tr>
        </tbody>
      </table>
    </div>

    <div v-else class="empty-state">
      <h2>No package versions found</h2>
      <p v-if="query || listedFilter !== 'all'">
        Try a different search or status filter.
      </p>
      <p v-else>This repository does not contain any package versions yet.</p>
    </div>

    <p v-if="!loading && items.length" class="manage-result-count">
      {{ formatNumber(totalHits) }} package version{{ totalHits === 1 ? '' : 's' }}
    </p>

    <Pagination
      v-if="pageCount > 1"
      :page="page"
      :page-count="pageCount"
      @change="changePage"
    />
  </section>
</template>
