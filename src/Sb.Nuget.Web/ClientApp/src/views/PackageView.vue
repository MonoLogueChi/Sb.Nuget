<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { ApiError, getPackage, toErrorMessage } from '../api/client'
import type { UiPackageDetail } from '../api/types'
import CopyButton from '../components/CopyButton.vue'
import PackageIcon from '../components/PackageIcon.vue'
import MarkdownView from '../components/MarkdownView.vue'
import ExternalLink from '../components/ExternalLink.vue'
import { formatDate, formatNumber } from '../utils/format'
import { safeHttpUrl } from '../utils/url'
import { updateDocumentTitle } from '../utils/title'

type ContentTab = 'readme' | 'dependencies' | 'usedby' | 'versions'
type InstallTab = 'dotnet' | 'nuget' | 'packageManager' | 'packageReference' | 'paket'

interface InstallOption {
  key: InstallTab
  label: string
  command: string
}

const route = useRoute()

const pkg = ref<UiPackageDetail | null>(null)
const loading = ref(false)
const notFound = ref(false)
const error = ref<string | null>(null)
const activeContentTab = ref<ContentTab>('readme')
const activeInstallTab = ref<InstallTab>('dotnet')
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
const latestDifferent = computed(
  () =>
    Boolean(pkg.value?.latestVersion) &&
    pkg.value?.latestVersion !== pkg.value?.version,
)
const hasReadme = computed(() => Boolean(pkg.value?.readmeMarkdown?.trim()))
const hasReleaseNotes = computed(() => Boolean(pkg.value?.releaseNotesMarkdown?.trim()))

const contentTabs: { key: ContentTab; label: string }[] = [
  { key: 'readme', label: 'README' },
  { key: 'dependencies', label: 'Dependencies' },
  { key: 'usedby', label: 'Used by' },
  { key: 'versions', label: 'Versions' },
]

const installTabs = computed<InstallOption[]>(() => {
  const current = pkg.value
  if (!current) {
    return []
  }

  return [
    {
      key: 'dotnet',
      label: '.NET CLI',
      command: `dotnet add package ${current.id} --version ${current.version}`,
    },
    {
      key: 'nuget',
      label: 'NuGet CLI',
      command: `nuget install ${current.id} -Version ${current.version}`,
    },
    {
      key: 'packageManager',
      label: 'Package Manager',
      command: `Install-Package ${current.id} -Version ${current.version}`,
    },
    {
      key: 'packageReference',
      label: 'PackageReference',
      command: `<PackageReference Include="${current.id}" Version="${current.version}" />`,
    },
    {
      key: 'paket',
      label: 'Paket',
      command: `paket add ${current.id} --version ${current.version}`,
    },
  ]
})

const activeInstall = computed(
  () =>
    installTabs.value.find((tab) => tab.key === activeInstallTab.value) ??
    installTabs.value[0] ??
    null,
)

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
    activeContentTab.value = 'readme'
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
        </div>
      </header>

      <div class="package-layout">
        <div class="package-main">
          <section class="card content-card install-card">
            <div class="section-heading">
              <h2>Install</h2>
              <a class="btn btn-secondary btn-sm" :href="pkg.downloadUrl" download>
                Download
              </a>
            </div>

            <div class="tab-strip command-tabs" role="tablist" aria-label="Install command type">
              <button
                v-for="tab in installTabs"
                :id="`install-tab-${tab.key}`"
                :key="tab.key"
                type="button"
                role="tab"
                class="tab-button"
                :class="{ 'is-active': activeInstallTab === tab.key }"
                :aria-selected="activeInstallTab === tab.key"
                aria-controls="install-panel"
                @click="activeInstallTab = tab.key"
              >
                {{ tab.label }}
              </button>
            </div>

            <div
              v-if="activeInstall"
              id="install-panel"
              class="install-command"
              role="tabpanel"
              :aria-labelledby="`install-tab-${activeInstall.key}`"
            >
              <code>{{ activeInstall.command }}</code>
              <CopyButton
                :text="activeInstall.command"
                :label="`Copy ${activeInstall.label} command`"
              />
            </div>

            <p class="hint">Choose the package manager syntax that fits your project.</p>
          </section>

          <section class="card content-card package-tabs-card">
            <div class="tab-strip package-tabs" role="tablist" aria-label="Package details">
              <button
                v-for="tab in contentTabs"
                :id="`content-tab-${tab.key}`"
                :key="tab.key"
                type="button"
                role="tab"
                class="tab-button"
                :class="{ 'is-active': activeContentTab === tab.key }"
                :aria-selected="activeContentTab === tab.key"
                aria-controls="content-panel"
                @click="activeContentTab = tab.key"
              >
                {{ tab.label }}
                <span v-if="tab.key === 'versions'" class="count-badge">
                  {{ pkg.versions.length }}
                </span>
              </button>
            </div>

            <div
              id="content-panel"
              class="package-tab-panel"
              role="tabpanel"
              :aria-labelledby="`content-tab-${activeContentTab}`"
            >
              <template v-if="activeContentTab === 'readme'">
                <MarkdownView v-if="hasReadme" :source="pkg.readmeMarkdown" />
                <p v-else class="muted">This package does not include a README.</p>

                <div v-if="hasReleaseNotes" class="release-notes">
                  <h3>Release notes</h3>
                  <MarkdownView :source="pkg.releaseNotesMarkdown" />
                </div>
              </template>

              <template v-else-if="activeContentTab === 'dependencies'">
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
                <p v-if="!pkg.dependencyGroups.length" class="muted">
                  This package has no dependencies.
                </p>
              </template>

              <template v-else-if="activeContentTab === 'usedby'">
                <ul v-if="pkg.dependents.length" class="plain-list" role="list">
                  <li
                    v-for="dependent in pkg.dependents"
                    :key="dependent.id"
                    class="dependent-row"
                  >
                    <RouterLink :to="{ name: 'package', params: { id: dependent.id } }">
                      {{ dependent.id }}
                    </RouterLink>
                    <span class="muted">
                      {{ formatNumber(dependent.totalDownloads) }} downloads
                    </span>
                    <p v-if="dependent.description" class="dependent-desc">
                      {{ dependent.description }}
                    </p>
                  </li>
                </ul>
                <p v-else class="muted">No packages depend on this package.</p>
              </template>

              <template v-else>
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
                        <span v-if="entry.isPrerelease" class="badge badge-prerelease badge-xs">
                          pre
                        </span>
                        <span v-if="!entry.listed" class="badge badge-warning badge-xs">
                          unlisted
                        </span>
                      </span>
                      <span class="version-meta">
                        {{ formatNumber(entry.downloads) }} downloads ·
                        {{ formatDate(entry.published) }}
                      </span>
                    </RouterLink>
                  </li>
                </ul>
                <p v-else class="muted">No versions are available.</p>
              </template>
            </div>
          </section>
        </div>

        <aside class="package-sidebar" aria-label="Package information">
          <section class="card content-card package-info">
            <h2>Package info</h2>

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
              <ExternalLink v-if="licenseUrl" :href="licenseUrl" class="text-link">
                License
              </ExternalLink>
              <ExternalLink v-if="projectUrl" :href="projectUrl" class="text-link">
                Project site
              </ExternalLink>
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
          </section>
        </aside>
      </div>
    </template>
  </section>
</template>
