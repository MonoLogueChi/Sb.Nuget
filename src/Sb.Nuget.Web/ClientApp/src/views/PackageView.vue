<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { ApiError, getPackage, toErrorMessage } from '../api/client'
import type { UiPackageDetail } from '../api/types'
import PackageIcon from '../components/PackageIcon.vue'
import MarkdownView from '../components/MarkdownView.vue'
import ExternalLink from '../components/ExternalLink.vue'
import { formatDate, formatNumber } from '../utils/format'
import { safeHttpUrl } from '../utils/url'
import { copyText } from '../utils/clipboard'
import { updateDocumentTitle } from '../utils/title'

const route = useRoute()

const pkg = ref<UiPackageDetail | null>(null)
const loading = ref(false)
const notFound = ref(false)
const error = ref<string | null>(null)
const copied = ref(false)
let copyTimer: number | undefined
let requestId = 0

const packageId = computed(() => {
  const raw = route.params.id
  const value = Array.isArray(raw) ? raw[0] : raw
  return value ?? ''
})

const packageVersion = computed(() => {
  const raw = route.params.version
  const value = Array.isArray(raw) ? raw[0] : raw
  return value ? value : null
})

const licenseUrl = computed(() => safeHttpUrl(pkg.value?.licenseUrl))
const projectUrl = computed(() => safeHttpUrl(pkg.value?.projectUrl))
const repositoryUrl = computed(() => safeHttpUrl(pkg.value?.repositoryUrl))
const repositoryLabel = computed(() =>
  pkg.value?.repositoryType ? `Repository (${pkg.value.repositoryType})` : 'Repository',
)
const installCommand = computed(() =>
  pkg.value ? `dotnet add package ${pkg.value.id} --version ${pkg.value.version}` : '',
)
const latestDifferent = computed(
  () =>
    Boolean(pkg.value?.latestVersion) &&
    pkg.value?.latestVersion !== pkg.value?.version,
)
const hasReadme = computed(() => Boolean(pkg.value?.readmeMarkdown?.trim()))
const hasReleaseNotes = computed(() => Boolean(pkg.value?.releaseNotesMarkdown?.trim()))
const hasDependencyGroups = computed(() => (pkg.value?.dependencyGroups.length ?? 0) > 0)

async function load(): Promise<void> {
  const id = packageId.value
  if (!id) {
    notFound.value = true
    return
  }

  const currentRequest = ++requestId
  loading.value = true
  notFound.value = false
  error.value = null
  pkg.value = null

  try {
    const data = await getPackage(id, packageVersion.value ?? undefined)
    if (currentRequest !== requestId) {
      return
    }
    pkg.value = data
    updateDocumentTitle(`${data.id} ${data.version}`)
  } catch (err) {
    if (currentRequest !== requestId) {
      return
    }
    if (err instanceof ApiError && err.status === 401) {
      return
    }
    if (err instanceof ApiError && err.status === 404) {
      notFound.value = true
      updateDocumentTitle('Package not found')
      return
    }
    error.value = toErrorMessage(err, 'Unable to load this package.')
  } finally {
    if (currentRequest === requestId) {
      loading.value = false
    }
  }
}

async function copyInstall(): Promise<void> {
  if (!installCommand.value) {
    return
  }
  const copiedOk = await copyText(installCommand.value)
  if (!copiedOk) {
    return
  }
  copied.value = true
  if (copyTimer !== undefined) {
    window.clearTimeout(copyTimer)
  }
  copyTimer = window.setTimeout(() => {
    copied.value = false
  }, 1800)
}

onBeforeUnmount(() => {
  if (copyTimer !== undefined) {
    window.clearTimeout(copyTimer)
  }
})

watch([packageId, packageVersion], () => {
  void load()
}, { immediate: true })
</script>

<template>
  <section class="page">
    <p v-if="loading" class="status-line" role="status">
      <span class="spinner" aria-hidden="true"></span>Loading package…
    </p>

    <div v-else-if="notFound" class="state-panel">
      <p class="state-eyebrow">404</p>
      <h1>Package not found</h1>
      <p class="state-message">
        We could not find <strong>{{ packageId }}</strong>
        <template v-if="packageVersion">
          version <strong>{{ packageVersion }}</strong>
        </template>
        in this repository.
      </p>
      <RouterLink class="btn btn-primary" to="/">Back to packages</RouterLink>
    </div>

    <div v-else-if="error" class="alert alert-error" role="alert">
      <p>{{ error }}</p>
      <button type="button" class="btn btn-secondary btn-sm" @click="load">Retry</button>
    </div>

    <template v-else-if="pkg">
      <header class="card package-hero">
        <PackageIcon :src="pkg.iconUrl" size="lg" :alt="`${pkg.id} package icon`" />

        <div class="package-hero-body">
          <div class="package-heading">
            <h1>{{ pkg.id }}</h1>
            <span class="badge badge-version">{{ pkg.version }}</span>
            <span v-if="pkg.isPrerelease" class="badge badge-prerelease">Prerelease</span>
            <span v-if="!pkg.isListed" class="badge badge-warning">Unlisted</span>
          </div>

          <p v-if="pkg.title && pkg.title !== pkg.id" class="package-title">{{ pkg.title }}</p>

          <p v-if="pkg.description || pkg.summary" class="package-description">
            {{ pkg.description || pkg.summary }}
          </p>

          <dl class="meta-grid">
            <div v-if="pkg.authors.length" class="meta-item">
              <dt>Authors</dt>
              <dd>{{ pkg.authors.join(', ') }}</dd>
            </div>
            <div class="meta-item">
              <dt>Published</dt>
              <dd>{{ formatDate(pkg.published) }}</dd>
            </div>
            <div class="meta-item">
              <dt>Downloads</dt>
              <dd>{{ formatNumber(pkg.downloads) }}</dd>
            </div>
            <div class="meta-item">
              <dt>Total downloads</dt>
              <dd>{{ formatNumber(pkg.totalDownloads) }}</dd>
            </div>
            <div class="meta-item">
              <dt>Last updated</dt>
              <dd>{{ formatDate(pkg.lastUpdated) }}</dd>
            </div>
          </dl>

          <p v-if="latestDifferent" class="latest-version">
            Latest version:
            <RouterLink
              :to="{ name: 'package', params: { id: pkg.id, version: pkg.latestVersion } }"
            >
              {{ pkg.latestVersion }}
            </RouterLink>
          </p>

          <div v-if="licenseUrl || projectUrl || repositoryUrl" class="external-links">
            <ExternalLink v-if="licenseUrl" :href="licenseUrl" class="text-link">License</ExternalLink>
            <ExternalLink v-if="projectUrl" :href="projectUrl" class="text-link">Project site</ExternalLink>
            <ExternalLink v-if="repositoryUrl" :href="repositoryUrl" class="text-link">
              {{ repositoryLabel }}
            </ExternalLink>
          </div>

          <ul v-if="pkg.packageTypes.length || pkg.tags.length" class="chip-row" role="list">
            <li v-for="type in pkg.packageTypes" :key="`type-${type}`" class="chip chip-type">
              {{ type }}
            </li>
            <li v-for="tag in pkg.tags" :key="`tag-${tag}`" class="chip">{{ tag }}</li>
          </ul>
        </div>
      </header>

      <div class="package-layout">
        <div class="package-main">
          <section class="card content-card">
            <h2>README</h2>
            <MarkdownView v-if="hasReadme" :source="pkg.readmeMarkdown" />
            <p v-else class="muted">This package does not include a README.</p>
          </section>

          <section v-if="hasReleaseNotes" class="card content-card">
            <h2>Release notes</h2>
            <MarkdownView :source="pkg.releaseNotesMarkdown" />
          </section>

          <section v-if="hasDependencyGroups" class="card content-card">
            <h2>Dependencies</h2>
            <div
              v-for="group in pkg.dependencyGroups"
              :key="`${group.targetFrameworkDisplay}-${group.targetFramework ?? ''}`"
              class="dependency-group"
            >
              <h3>{{ group.targetFrameworkDisplay || group.targetFramework || 'All frameworks' }}</h3>
              <ul v-if="group.dependencies.length" class="plain-list" role="list">
                <li
                  v-for="dependency in group.dependencies"
                  :key="`${dependency.id} ${dependency.versionRange}`"
                >
                  <RouterLink :to="{ name: 'package', params: { id: dependency.id } }">
                    {{ dependency.id }}
                  </RouterLink>
                  <span class="muted">{{ dependency.versionRange }}</span>
                </li>
              </ul>
              <p v-else class="muted">No dependencies for this target framework.</p>
            </div>
          </section>

          <section class="card content-card">
            <h2>Used by</h2>
            <ul v-if="pkg.dependents.length" class="plain-list" role="list">
              <li v-for="dependent in pkg.dependents" :key="dependent.id" class="dependent-row">
                <RouterLink :to="{ name: 'package', params: { id: dependent.id } }">
                  {{ dependent.id }}
                </RouterLink>
                <span class="muted">{{ formatNumber(dependent.totalDownloads) }} downloads</span>
                <p v-if="dependent.description" class="dependent-desc">{{ dependent.description }}</p>
              </li>
            </ul>
            <p v-else class="muted">No packages depend on this package.</p>
          </section>
        </div>

        <aside class="package-sidebar" aria-label="Package actions and versions">
          <section class="card content-card">
            <h2>Install</h2>
            <div class="install-command">
              <code>{{ installCommand }}</code>
              <button
                type="button"
                class="btn btn-secondary btn-sm"
                :aria-label="copied ? 'Install command copied' : 'Copy install command'"
                @click="copyInstall"
              >
                {{ copied ? 'Copied' : 'Copy' }}
              </button>
            </div>
            <a class="btn btn-primary download-button" :href="pkg.downloadUrl" download>
              Download package
            </a>
            <p class="hint">You can also install this package from the NuGet CLI.</p>
          </section>

          <section class="card content-card">
            <h2>Versions <span class="count-badge">{{ pkg.versions.length }}</span></h2>
            <ul v-if="pkg.versions.length" class="version-list" role="list">
              <li
                v-for="entry in pkg.versions"
                :key="entry.version"
                :class="{ 'is-selected': entry.selected }"
              >
                <RouterLink
                  class="version-link"
                  :to="{ name: 'package', params: { id: pkg.id, version: entry.version } }"
                  :aria-current="entry.selected ? 'page' : undefined"
                >
                  <span class="version-heading">
                    <span class="version-number">{{ entry.version }}</span>
                    <span v-if="entry.isPrerelease" class="badge badge-prerelease badge-xs">pre</span>
                    <span v-if="!entry.listed" class="badge badge-warning badge-xs">unlisted</span>
                  </span>
                  <span class="version-meta">
                    {{ formatNumber(entry.downloads) }} downloads · {{ formatDate(entry.published) }}
                  </span>
                </RouterLink>
              </li>
            </ul>
            <p v-else class="muted">No versions are available.</p>
          </section>
        </aside>
      </div>
    </template>
  </section>
</template>
