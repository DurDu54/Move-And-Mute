<template>
  <div>
    <NuxtRouteAnnouncer />
    <NuxtPage />
  </div>
</template>

<script setup lang="ts">
const route = useRoute()
const { locale, setLocaleCookie } = useI18n()

watch(locale, (value) => {
  if (route.meta.i18n !== false) setLocaleCookie(value)
})

onMounted(() => {
  if (route.meta.i18n !== false) setLocaleCookie(locale.value)
})
</script>
