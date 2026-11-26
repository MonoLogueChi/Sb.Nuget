<script setup lang="ts">
import { RouterLink } from 'vue-router'
import PackageIcon from './PackageIcon.vue'
import { formatNumber } from '../utils/format'
import type { UiPackageSummary } from '../api/types'

defineProps<{
  pkg: UiPackageSummary
}>()
</script>

<template>
  <article class="package-card">
    <PackageIcon :src="pkg.iconUrl" size="md" class="package-card-icon" />
    <div class="package-card-body">
      <div class="package-card-title">
        <RouterLink
          class="package-id"
          :to="{ name: 'package', params: { id: pkg.id, version: pkg.version } }"
        >
          {{ pkg.id }}
        </RouterLink>
        <span class="badge badge-version">{{ pkg.version }}</span>
      </div>

      <p v-if="pkg.description" class="package-desc">{{ pkg.description }}</p>
      <p v-else class="package-desc muted">No description provided.</p>

      <div class="package-meta">
        <span v-if="pkg.authors.length">By {{ pkg.authors.join(', ') }}</span>
        <span>{{ formatNumber(pkg.totalDownloads) }} downloads</span>
      </div>

      <ul v-if="pkg.tags.length" class="chip-row" role="list">
        <li v-for="tag in pkg.tags.slice(0, 8)" :key="tag" class="chip">{{ tag }}</li>
      </ul>
    </div>
  </article>
</template>
