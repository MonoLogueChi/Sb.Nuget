<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import Logo from '../components/Logo.vue'
import { currentUser, signIn } from '../auth/session'
import { toErrorMessage } from '../api/client'
import { settings } from '../settings'

const router = useRouter()
const username = ref('')
const password = ref('')
const submitting = ref(false)
const error = ref<string | null>(null)

onMounted(() => {
  if (currentUser.value) {
    void router.replace({ name: 'packages' })
  }
})

async function handleSubmit(): Promise<void> {
  if (submitting.value) {
    return
  }
  error.value = null
  const trimmedUsername = username.value.trim()
  if (!trimmedUsername || !password.value) {
    error.value = 'Enter your username and password.'
    return
  }

  submitting.value = true
  try {
    await signIn(trimmedUsername, password.value)
    password.value = ''
    await router.push({ name: 'packages' })
  } catch (err) {
    error.value = toErrorMessage(err, 'Unable to sign in. Please try again.')
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="auth-page">
    <div class="auth-card">
      <div class="auth-brand">
        <Logo class="auth-logo" />
        <span>{{ settings.title || 'Sb.Nuget' }}</span>
      </div>

      <div>
        <h1>Sign in</h1>
        <p class="auth-subtitle">Sign in to browse and publish packages.</p>
      </div>

      <form class="auth-form" @submit.prevent="handleSubmit">
        <div class="field">
          <label for="username">Username</label>
          <input
            id="username"
            v-model="username"
            name="username"
            type="text"
            autocomplete="username"
            required
            :disabled="submitting"
            autofocus
          />
        </div>

        <div class="field">
          <label for="password">Password</label>
          <input
            id="password"
            v-model="password"
            name="password"
            type="password"
            autocomplete="current-password"
            required
            :disabled="submitting"
          />
        </div>

        <p v-if="error" class="alert alert-error auth-error" role="alert">{{ error }}</p>

        <button type="submit" class="btn btn-primary auth-submit" :disabled="submitting">
          {{ submitting ? 'Signing in…' : 'Sign in' }}
        </button>
      </form>

      <p class="auth-footnote">Private NuGet repository. Access is limited to configured users.</p>
    </div>
  </div>
</template>
