<script setup lang="ts">
withDefaults(
  defineProps<{
    title: string
    message?: string
  }>(),
  {
    message: '',
  },
)
</script>

<template>
  <div class="empty-state">
    <svg viewBox="0 0 48 48" aria-hidden="true" focusable="false">
      <path
        d="M10 16.5 24 9l14 7.5v15L24 39 10 31.5z"
        fill="none"
        stroke="currentColor"
        stroke-width="2"
        stroke-linejoin="round"
      />
      <path
        d="M10 16.5 24 24l14-7.5M24 24v15"
        fill="none"
        stroke="currentColor"
        stroke-width="2"
        stroke-linejoin="round"
      />
    </svg>
    <h2>{{ title }}</h2>
    <p v-if="message">{{ message }}</p>
    <slot />
  </div>
</template>
