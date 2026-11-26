<script setup lang="ts">
const logoSrc = `${import.meta.env.BASE_URL}logo.png`
</script>

<template>
  <img class="logo-img" :src="logoSrc" alt="" aria-hidden="true" />
</template>
