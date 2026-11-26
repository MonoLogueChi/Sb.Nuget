<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { ApiError, toErrorMessage, uploadPackages } from '../api/client'
import type { UiUploadResult } from '../api/types'
import { loadSettings, settings } from '../settings'
import { formatBytes } from '../utils/format'

const MAX_FILES = 20

const files = ref<File[]>([])
const progress = ref(0)
const uploading = ref(false)
const results = ref<UiUploadResult[]>([])
const error = ref<string | null>(null)
const notice = ref<string | null>(null)
const dragging = ref(false)
const fileInput = ref<HTMLInputElement | null>(null)

const configLoaded = computed(() => settings.loaded)
const configError = computed(() => settings.error)
const readOnly = computed(() => settings.isReadOnlyMode)
const canUpload = computed(
  () => configLoaded.value && !readOnly.value && !uploading.value && files.value.length > 0,
)

onMounted(() => {
  void loadSettings()
})

function isSupported(file: File): boolean {
  const name = file.name.toLowerCase()
  return name.endsWith('.nupkg') || name.endsWith('.snupkg')
}

function fileKind(file: File): 'package' | 'symbol' {
  return file.name.toLowerCase().endsWith('.snupkg') ? 'symbol' : 'package'
}

function addFiles(incoming: FileList | File[] | null | undefined): void {
  notice.value = null
  if (!incoming) {
    return
  }

  const list = Array.from(incoming)
  const supported = list.filter(isSupported)
  const ignored = list.length - supported.length

  const existing = new Set(files.value.map((file) => `${file.name}:${file.size}:${file.lastModified}`))
  const unique: File[] = []
  for (const file of supported) {
    const key = `${file.name}:${file.size}:${file.lastModified}`
    if (existing.has(key)) {
      continue
    }
    existing.add(key)
    unique.push(file)
  }

  const room = Math.max(0, MAX_FILES - files.value.length)
  const accepted = unique.slice(0, room)

  const messages: string[] = []
  if (ignored > 0) {
    messages.push(
      `${ignored} unsupported file${ignored === 1 ? '' : 's'} ignored. Only .nupkg and .snupkg files are accepted.`,
    )
  }
  if (unique.length > accepted.length) {
    messages.push(`You can upload at most ${MAX_FILES} files at once.`)
  }
  if (messages.length) {
    notice.value = messages.join(' ')
  }

  if (accepted.length) {
    files.value = [...files.value, ...accepted]
    results.value = []
    error.value = null
    progress.value = 0
  }
}

function onFileSelect(event: Event): void {
  const input = event.target as HTMLInputElement
  addFiles(input.files)
  input.value = ''
}

function openPicker(): void {
  if (readOnly.value || uploading.value) {
    return
  }
  fileInput.value?.click()
}

function removeFile(index: number): void {
  files.value = files.value.filter((_file, fileIndex) => fileIndex !== index)
  if (!files.value.length) {
    progress.value = 0
  }
}

function clearFiles(): void {
  files.value = []
  progress.value = 0
  notice.value = null
}

function onDragOver(event: DragEvent): void {
  if (readOnly.value || uploading.value) {
    return
  }
  event.preventDefault()
  dragging.value = true
}

function onDragLeave(event: DragEvent): void {
  event.preventDefault()
  dragging.value = false
}

function onDrop(event: DragEvent): void {
  event.preventDefault()
  dragging.value = false
  if (readOnly.value || uploading.value) {
    return
  }
  addFiles(event.dataTransfer?.files)
}

async function submitUpload(): Promise<void> {
  if (!canUpload.value) {
    return
  }
  uploading.value = true
  error.value = null
  notice.value = null
  results.value = []
  progress.value = 0

  try {
    results.value = await uploadPackages(files.value, (update) => {
      progress.value = update.percent
    })
    progress.value = 100
    if (results.value.every((result) => result.success)) {
      files.value = []
    }
  } catch (err) {
    if (err instanceof ApiError && err.status === 401) {
      return
    }
    error.value = toErrorMessage(err, 'Upload failed. Please try again.')
  } finally {
    uploading.value = false
  }
}
</script>

<template>
  <section class="page">
    <div class="page-header">
      <h1>Upload packages</h1>
      <p class="page-subtitle">Publish one or more .nupkg or .snupkg files to this repository.</p>
    </div>

    <p v-if="!configLoaded && !configError" class="status-line" role="status">
      <span class="spinner" aria-hidden="true"></span>Loading upload settings…
    </p>

    <div v-else-if="configError" class="alert alert-error" role="alert">
      <p>{{ configError }}</p>
      <button type="button" class="btn btn-secondary btn-sm" @click="loadSettings(true)">
        Retry
      </button>
    </div>

    <div v-else-if="readOnly" class="alert alert-warning" role="status">
      <strong>Read-only mode.</strong>
      <span>This repository is currently read-only. Uploads are disabled.</span>
    </div>

    <template v-if="configLoaded && !readOnly">
      <div
        class="dropzone"
        :class="{ 'is-dragging': dragging, 'is-busy': uploading }"
        @dragover="onDragOver"
        @dragenter="onDragOver"
        @dragleave="onDragLeave"
        @drop="onDrop"
      >
        <input
          ref="fileInput"
          class="visually-hidden"
          type="file"
          multiple
          accept=".nupkg,.snupkg"
          tabindex="-1"
          aria-hidden="true"
          :disabled="uploading"
          @change="onFileSelect"
        />
        <svg viewBox="0 0 48 48" aria-hidden="true" focusable="false">
          <path
            d="M24 32V12m0 0-7 7m7-7 7 7"
            fill="none"
            stroke="currentColor"
            stroke-width="2.4"
            stroke-linecap="round"
            stroke-linejoin="round"
          />
          <path
            d="M10 30v5a4 4 0 0 0 4 4h20a4 4 0 0 0 4-4v-5"
            fill="none"
            stroke="currentColor"
            stroke-width="2.4"
            stroke-linecap="round"
          />
        </svg>
        <p class="dropzone-title">Drag and drop packages here</p>
        <p class="dropzone-sub">Add .nupkg packages and optional .snupkg symbol packages</p>
        <button type="button" class="btn btn-secondary" :disabled="uploading" @click="openPicker">
          Browse files
        </button>
        <p class="dropzone-hint">
          <span>Up to {{ MAX_FILES }} files per upload</span>
          <span v-if="settings.maxPackageSizeGiB > 0">
            · max {{ settings.maxPackageSizeGiB }} GiB per file
          </span>
        </p>
      </div>

      <p v-if="notice" class="alert alert-warning" role="status">{{ notice }}</p>

      <div v-if="files.length" class="selected-files">
        <div class="selected-files-header">
          <h2>{{ files.length }} file{{ files.length === 1 ? '' : 's' }} selected</h2>
          <button
            type="button"
            class="btn btn-ghost btn-sm"
            :disabled="uploading"
            @click="clearFiles"
          >
            Clear all
          </button>
        </div>

        <ul class="file-list" role="list">
          <li
            v-for="(file, index) in files"
            :key="`${file.name}:${file.size}:${file.lastModified}`"
            class="file-row"
          >
            <span class="file-kind" :class="`file-kind-${fileKind(file)}`">
              {{ fileKind(file) }}
            </span>
            <span class="file-name" :title="file.name">{{ file.name }}</span>
            <span class="file-size">{{ formatBytes(file.size) }}</span>
            <button
              type="button"
              class="btn btn-ghost btn-sm"
              :disabled="uploading"
              @click="removeFile(index)"
            >
              Remove<span class="visually-hidden"> {{ file.name }}</span>
            </button>
          </li>
        </ul>

        <div class="upload-actions">
          <button
            type="button"
            class="btn btn-primary"
            :disabled="!canUpload"
            @click="submitUpload"
          >
            {{ uploading ? 'Uploading…' : 'Upload packages' }}
          </button>
        </div>
      </div>

      <div v-if="uploading || progress > 0" class="upload-progress">
        <div class="progress-label">
          <span>{{ uploading ? 'Uploading…' : 'Upload complete' }}</span>
          <span>{{ progress }}%</span>
        </div>
        <div
          class="progress-track"
          role="progressbar"
          aria-label="Upload progress"
          aria-valuemin="0"
          aria-valuemax="100"
          :aria-valuenow="progress"
        >
          <div class="progress-bar" :style="{ width: `${progress}%` }"></div>
        </div>
      </div>

      <div v-if="error" class="alert alert-error" role="alert">
        <p>{{ error }}</p>
      </div>

      <section v-if="results.length" class="results-section">
        <h2>Upload results</h2>
        <p class="muted">
          Results are reported per file. Symbol packages require the matching package in the same
          upload batch or already published to the repository.
        </p>

        <div class="table-scroll">
          <table class="data-table">
            <caption class="visually-hidden">Package upload results</caption>
            <thead>
              <tr>
                <th scope="col">File</th>
                <th scope="col">Kind</th>
                <th scope="col">Status</th>
                <th scope="col">Package</th>
                <th scope="col">Message</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(result, index) in results" :key="`${result.fileName}-${index}`">
                <td>{{ result.fileName }}</td>
                <td>{{ result.kind === 'symbol' ? 'Symbol' : 'Package' }}</td>
                <td>
                  <span
                    class="badge"
                    :class="result.success ? 'badge-success' : 'badge-danger'"
                  >
                    {{ result.success ? 'Success' : 'Failed' }}
                  </span>
                  <span class="status-code muted">HTTP {{ result.statusCode }}</span>
                </td>
                <td>
                  <RouterLink
                    v-if="result.success && result.packageId && result.version"
                    :to="{
                      name: 'package',
                      params: { id: result.packageId, version: result.version },
                    }"
                  >
                    {{ result.packageId }}
                  </RouterLink>
                  <template v-else-if="result.packageId">
                    {{ result.packageId }}<template v-if="result.version"> {{ result.version }}</template>
                  </template>
                  <span v-else class="muted">—</span>
                </td>
                <td>{{ result.message }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>
  </section>
</template>
