<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { ApiError, searchPackages, toErrorMessage } from '../api/client'
import type { UiPackageSummary } from '../api/types'
import PackageCard from '../components/PackageCard.vue'
import Pagination from '../components/Pagination.vue'
import EmptyState from '../components/EmptyState.vue'
import { formatNumber } from '../utils/format'

const PAGE_SIZE = 20

const route = useRoute()
const router = useRouter()

const items = ref<UiPackageSummary[]>([])
const totalHits = ref(0)
const loading = ref(false)
const error = ref<string | null>(null)
const searchInput = ref('')
let requestId = 0

const q = computed(() => (typeof route.query.q === 'string' ? route.query.q : ''))
const prerelease = computed(() => {
  const raw = route.query.prerelease
  const value = Array.isArray(raw) ? raw[0] : raw
  return value !== 'false'
})
const page = computed(() => {
  const raw = route.query.page
  const value = Number(Array.isArray(raw) ? raw[0] : raw)
  return Number.isFinite(value) && value >= 1 ? Math.floor(value) : 1
})
const skip = computed(() => (page.value - 1) * PAGE_SIZE)
const pageCount = computed(() => Math.max(1, Math.ceil(totalHits.value / PAGE_SIZE)))
const resultLabel = computed(() => {
  const count = formatNumber(totalHits.value)
  return totalHits.value === 1 ? '1 package' : `${count} packages`
})

async function load(): Promise<void> {
  const currentRequest = ++requestId
  loading.value = true
  error.value = null
  try {
    const result = await searchPackages({
      q: q.value,
      skip: skip.value,
      take: PAGE_SIZE,
      prerelease: prerelease.value,
    })
    if (currentRequest !== requestId) {
      return
    }
    items.value = result.data ?? []
    totalHits.value = result.totalHits ?? 0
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

function updateQuery(patch: { q?: string; prerelease?: boolean; page?: number }): void {
  const query: Record<string, string> = {}

  const nextQuery = patch.q !== undefined ? patch.q : q.value
  if (nextQuery) {
    query.q = nextQuery
  }

  const nextPrerelease = patch.prerelease !== undefined ? patch.prerelease : prerelease.value
  if (!nextPrerelease) {
    query.prerelease = 'false'
  }

  const nextPage = patch.page !== undefined ? patch.page : page.value
  if (nextPage > 1) {
    query.page = String(nextPage)
  }

  void router.push({ name: 'packages', query }).catch(() => undefined)
}

function submitSearch(): void {
  updateQuery({ q: searchInput.value.trim(), page: 1 })
}

function togglePrerelease(event: Event): void {
  const target = event.target as HTMLInputElement
  updateQuery({ prerelease: target.checked, page: 1 })
}

function changePage(nextPage: number): void {
  updateQuery({ page: nextPage })
}

watch(
  () => route.query,
  () => {
    searchInput.value = q.value
    void load()
  },
  { immediate: true },
)
</script>

<template>
  <section class="page">
    <div class="page-header">
      <h1>Packages</h1>
      <p class="page-subtitle">Browse packages published to this repository.</p>
    </div>

    <form class="search-form" role="search" @submit.prevent="submitSearch">
      <label class="visually-hidden" for="package-search">Search packages</label>
      <input
        id="package-search"
        v-model="searchInput"
        class="search-input"
        type="search"
        placeholder="Search by package id, tag, or description"
        autocomplete="off"
        spellcheck="false"
      />
      <button type="submit" class="btn btn-primary">Search</button>
    </form>

    <div class="list-toolbar">
      <label class="checkbox-field">
        <input type="checkbox" :checked="prerelease" @change="togglePrerelease" />
        <span>Include prerelease</span>
      </label>
      <span v-if="!loading && !error" class="result-count" aria-live="polite">
        {{ resultLabel }}
      </span>
    </div>

    <p v-if="loading" class="sr-only" role="status">Loading packages</p>
    <div v-if="loading" class="skeleton-list" aria-hidden="true">
      <div v-for="n in 5" :key="n" class="skeleton-card"></div>
    </div>

    <div v-else-if="error" class="alert alert-error" role="alert">
      <p>{{ error }}</p>
      <button type="button" class="btn btn-secondary btn-sm" @click="load">Retry</button>
    </div>

    <template v-else>
      <ul v-if="items.length" class="package-list" role="list">
        <li v-for="item in items" :key="`${item.id}@${item.version}`">
          <PackageCard :pkg="item" />
        </li>
      </ul>

      <EmptyState
        v-else-if="q"
        title="No packages found"
        :message="`No packages match “${q}”. Try a different search, or include prerelease versions.`"
      />

      <EmptyState
        v-else
        title="No packages yet"
        message="This repository does not contain any packages yet. Upload a package to get started."
      >
        <RouterLink class="btn btn-primary" to="/upload">Upload a package</RouterLink>
      </EmptyState>

      <Pagination
        v-if="pageCount > 1"
        :page="page"
        :page-count="pageCount"
        @change="changePage"
      />
    </template>
  </section>
</template>
