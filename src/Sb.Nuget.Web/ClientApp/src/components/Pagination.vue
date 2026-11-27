<script setup lang="ts">
import { computed } from 'vue'

const props = defineProps<{
  page: number
  pageCount: number
}>()

const emit = defineEmits<{
  (event: 'change', page: number): void
}>()

const pageItems = computed<Array<number | 'ellipsis'>>(() => {
  if (props.pageCount <= 7) {
    return Array.from({ length: props.pageCount }, (_, index) => index + 1)
  }

  const items: Array<number | 'ellipsis'> = [1]
  const start = Math.max(2, props.page - 1)
  const end = Math.min(props.pageCount - 1, props.page + 1)

  if (start > 2) {
    items.push('ellipsis')
  }
  for (let page = start; page <= end; page++) {
    items.push(page)
  }
  if (end < props.pageCount - 1) {
    items.push('ellipsis')
  }
  items.push(props.pageCount)
  return items
})

function go(page: number): void {
  if (page >= 1 && page <= props.pageCount && page !== props.page) {
    emit('change', page)
  }
}
</script>

<template>
  <nav class="pagination" aria-label="Pagination">
    <button
      type="button"
      class="btn btn-secondary"
      :disabled="page <= 1"
      @click="go(page - 1)"
    >
      Previous
    </button>

    <div class="pagination-pages">
      <template v-for="(item, index) in pageItems" :key="`${item}-${index}`">
        <span v-if="item === 'ellipsis'" class="pagination-ellipsis" aria-hidden="true">
          …
        </span>
        <button
          v-else
          type="button"
          class="pagination-page"
          :class="{ 'is-active': item === page }"
          :aria-current="item === page ? 'page' : undefined"
          :aria-label="`Go to page ${item}`"
          @click="go(item)"
        >
          {{ item }}
        </button>
      </template>
    </div>

    <span class="pagination-status">Page {{ page }} of {{ pageCount }}</span>

    <button
      type="button"
      class="btn btn-secondary"
      :disabled="page >= pageCount"
      @click="go(page + 1)"
    >
      Next
    </button>
  </nav>
</template>
