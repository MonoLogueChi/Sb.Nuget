<script setup lang="ts">
import { computed, ref, watch } from 'vue'

const props = withDefaults(
  defineProps<{
    src?: string | null
    alt?: string
    size?: 'sm' | 'md' | 'lg'
  }>(),
  {
    src: null,
    alt: '',
    size: 'md',
  },
)

const failed = ref(false)
const showImage = computed(() => Boolean(props.src) && !failed.value)

watch(
  () => props.src,
  () => {
    failed.value = false
  },
)
</script>

<template>
  <span class="package-icon" :class="`package-icon-${size}`">
    <img
      v-if="showImage"
      :src="src ?? ''"
      :alt="alt"
      loading="lazy"
      decoding="async"
      @error="failed = true"
    />
    <svg v-else class="package-icon-placeholder" viewBox="0 0 48 48" aria-hidden="true" focusable="false">
      <rect width="48" height="48" rx="10" fill="var(--color-icon-bg)" />
      <path
        d="M24 7.5 39.5 16v16L24 40.5 8.5 32V16z"
        fill="none"
        stroke="var(--color-icon-fg)"
        stroke-width="2.4"
        stroke-linejoin="round"
      />
      <path
        d="M8.5 16 24 24.5 39.5 16M24 24.5v16"
        fill="none"
        stroke="var(--color-icon-fg)"
        stroke-width="2.4"
        stroke-linejoin="round"
      />
    </svg>
  </span>
</template>
