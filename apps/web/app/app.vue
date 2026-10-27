<template>
  <div>
    <NuxtRouteAnnouncer />
    <NuxtPage />
    <AnalyticsConsent />
  </div>
</template>

<script setup lang="ts">
const route = useRoute()
const { locale, setLocaleCookie } = useI18n()

// Invites select the room language even before the room client has mounted.
// All manifests share one app id; no guest or room code enters the launch URL.
const appLocale = computed(() => {
  if (route.path.startsWith('/oda/')) return 'tr'
  if (route.path.startsWith('/sala/')) return 'es'
  if (route.path.startsWith('/room/')) return 'en'
  return ['tr', 'en', 'es'].includes(locale.value) ? locale.value : 'en'
})

useHead(() => ({
  link: [{ key: 'app-manifest', rel: 'manifest', href: `/manifests/${appLocale.value}.webmanifest` }],
}))

watch(locale, (value) => {
  if (route.meta.i18n !== false) setLocaleCookie(value)
})

onMounted(() => {
  if (route.meta.i18n !== false) setLocaleCookie(locale.value)
})
</script>
