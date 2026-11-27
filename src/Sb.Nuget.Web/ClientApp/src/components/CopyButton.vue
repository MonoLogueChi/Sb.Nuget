<script setup lang="ts">
import { onBeforeUnmount, ref } from 'vue'
import { copyText } from '../utils/clipboard'

const props = withDefaults(
  defineProps<{
    text: string
    label?: string
  }>(),
  {
    label: 'Copy',
  },
)

const copied = ref(false)
let timer: number | undefined

async function copy(): Promise<void> {
  const ok = await copyText(props.text)
  if (!ok) {
    return
  }

  copied.value = true
  if (timer !== undefined) {
    window.clearTimeout(timer)
  }
  timer = window.setTimeout(() => {
    copied.value = false
  }, 1600)
}

onBeforeUnmount(() => {
  if (timer !== undefined) {
    window.clearTimeout(timer)
  }
})
</script>

<template>
  <button
    type="button"
    class="icon-button"
    :class="{ 'is-copied': copied }"
    :aria-label="copied ? 'Copied' : label"
    :title="copied ? 'Copied' : label"
    @click="copy"
  >
    <svg
      v-if="!copied"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      stroke-width="1.8"
      aria-hidden="true"
      focusable="false"
    >
      <rect x="8" y="8" width="11" height="11" />
      <path d="M16 8V5H5v11h3" />
    </svg>
    <svg
      v-else
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      stroke-width="2"
      aria-hidden="true"
      focusable="false"
    >
      <path d="m5 12 4 4L19 6" />
    </svg>
  </button>
</template>
