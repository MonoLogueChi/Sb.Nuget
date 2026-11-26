<script setup lang="ts">
import { computed, watch } from 'vue'
import { RouterView, useRoute } from 'vue-router'
import AppHeader from './components/AppHeader.vue'
import { currentUser } from './auth/session'
import { router } from './router'
import { loadSettings, settings } from './settings'
import { updateDocumentTitle } from './utils/title'

const route = useRoute()
const isBlank = computed(() => route.meta.layout === 'blank')

watch(
  currentUser,
  async (user) => {
    if (!user) {
      return
    }
    await loadSettings()
    const current = router.currentRoute.value
    if (current.name === 'package') {
      // The package view sets a more specific title once the package is loaded.
      return
    }
    const title = typeof current.meta.title === 'string' ? current.meta.title : null
    updateDocumentTitle(title)
  },
  { immediate: true },
)
</script>

<template>
  <a class="skip-link" href="#main">Skip to content</a>
  <div class="app-shell">
    <AppHeader v-if="!isBlank" />
    <main id="main" class="app-main" :class="{ 'app-main-blank': isBlank }">
      <RouterView />
    </main>
    <footer v-if="!isBlank" class="app-footer">
      <span>{{ settings.title || 'Sb.Nuget' }}</span>
      <span aria-hidden="true">·</span>
      <span>NuGet package repository</span>
    </footer>
  </div>
</template>
