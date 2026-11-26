<script setup lang="ts">
import { RouterLink } from 'vue-router'
</script>

<template>
  <section class="state-panel">
    <p class="state-eyebrow">404</p>
    <h1>Page not found</h1>
    <p class="state-message">The page you requested does not exist.</p>
    <RouterLink class="btn btn-primary" to="/">Back to packages</RouterLink>
  </section>
</template>
