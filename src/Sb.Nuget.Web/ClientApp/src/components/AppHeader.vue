<script setup lang="ts">
import { computed, ref } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import Logo from './Logo.vue'
import { currentUser, signOut } from '../auth/session'
import { settings } from '../settings'

const route = useRoute()
const router = useRouter()
const loggingOut = ref(false)

const isPackages = computed(() => route.path === '/' || route.path.startsWith('/packages/'))
const isUpload = computed(() => route.path === '/upload')
const isConfigure = computed(() => route.path === '/configure')
const isManage = computed(() => route.path === '/manage')
const isStats = computed(() => route.path === '/stats')
const username = computed(() => currentUser.value?.username ?? '')

async function handleLogout(): Promise<void> {
  if (loggingOut.value) {
    return
  }
  loggingOut.value = true
  try {
    await signOut()
    await router.push({ name: 'login' })
  } finally {
    loggingOut.value = false
  }
}
</script>

<template>
  <header class="site-header">
    <div class="site-header-inner">
      <RouterLink class="brand" to="/" :aria-label="`${settings.title || 'Sb.Nuget'} home`">
        <Logo class="brand-logo" />
        <span class="brand-name">{{ settings.title || 'Sb.Nuget' }}</span>
      </RouterLink>

      <nav class="site-nav" aria-label="Main">
        <RouterLink
          class="nav-link"
          to="/"
          :class="{ 'is-active': isPackages }"
          :aria-current="isPackages ? 'page' : undefined"
        >
          Packages
        </RouterLink>
        <RouterLink
          class="nav-link"
          to="/upload"
          :class="{ 'is-active': isUpload }"
          :aria-current="isUpload ? 'page' : undefined"
        >
          Upload
        </RouterLink>
        <RouterLink
          class="nav-link"
          to="/configure"
          :class="{ 'is-active': isConfigure }"
          :aria-current="isConfigure ? 'page' : undefined"
        >
          Configure
        </RouterLink>
        <RouterLink
          class="nav-link"
          to="/manage"
          :class="{ 'is-active': isManage }"
          :aria-current="isManage ? 'page' : undefined"
        >
          Manage
        </RouterLink>
        <RouterLink
          class="nav-link"
          to="/stats"
          :class="{ 'is-active': isStats }"
          :aria-current="isStats ? 'page' : undefined"
        >
          Stats
        </RouterLink>
      </nav>

      <div class="user-area">
        <span class="user-name" :title="username">
          <svg class="user-icon" viewBox="0 0 20 20" aria-hidden="true" focusable="false">
            <circle cx="10" cy="7" r="3.2" fill="none" stroke="currentColor" stroke-width="1.6" />
            <path
              d="M4 16.5c.8-2.6 3.1-4 6-4s5.2 1.4 6 4"
              fill="none"
              stroke="currentColor"
              stroke-width="1.6"
              stroke-linecap="round"
            />
          </svg>
          <span class="user-name-text">{{ username }}</span>
        </span>
        <button
          type="button"
          class="btn btn-secondary btn-sm"
          :disabled="loggingOut"
          @click="handleLogout"
        >
          {{ loggingOut ? 'Signing out…' : 'Log out' }}
        </button>
      </div>
    </div>
  </header>
</template>
