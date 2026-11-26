<script setup lang="ts">
const props = defineProps<{
  page: number
  pageCount: number
}>()

const emit = defineEmits<{
  (event: 'change', page: number): void
}>()

function go(delta: number): void {
  const next = props.page + delta
  if (next >= 1 && next <= props.pageCount) {
    emit('change', next)
  }
}
</script>

<template>
  <nav class="pagination" aria-label="Pagination">
    <button
      type="button"
      class="btn btn-secondary"
      :disabled="page <= 1"
      @click="go(-1)"
    >
      Previous
    </button>
    <span class="pagination-status">Page {{ page }} of {{ pageCount }}</span>
    <button
      type="button"
      class="btn btn-secondary"
      :disabled="page >= pageCount"
      @click="go(1)"
    >
      Next
    </button>
  </nav>
</template>
