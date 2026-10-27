<template>
  <header class="site-header">
    <NuxtLink class="brand" :to="homePath" :aria-label="t('shared.home')">
      <img class="brand-logo" src="/brand/logo.svg" width="192" height="40" alt="" aria-hidden="true">
    </NuxtLink>
    <p class="header-tagline">{{ t('shared.tagline') }}</p>
    <div class="header-actions">
      <label class="sr-only" for="site-language">{{ t('shared.language') }}</label>
      <select id="site-language" class="locale-select" :value="locale" @change="changeLanguage">
        <option value="tr">Türkçe</option>
        <option value="en">English</option>
        <option value="es">Español</option>
      </select>
      <NuxtLink v-if="!roomCode" class="subtle-link header-help" :to="localePath('how-to-play')">{{ t('shared.howToPlay') }}</NuxtLink>
      <button v-else class="btn btn-quiet" type="button" @click="$emit('more')">•••</button>
    </div>
  </header>
</template>

<script setup lang="ts">
const props = defineProps<{ roomCode?: string }>()
defineEmits<{ more: [] }>()
const { locale, t, setLocale, loadLocaleMessages, setLocaleCookie } = useI18n()
const localePath = useLocalePath()
const homePath = computed(() => localePath('/'))

function roomPath(language: string, code: string) {
  const segment = language === 'tr' ? 'oda' : language === 'es' ? 'sala' : 'room'
  return `/${segment}/${encodeURIComponent(code)}`
}

async function changeLanguage(event: Event) {
  const language = (event.target as HTMLSelectElement).value
  if (props.roomCode) {
    await loadLocaleMessages(language)
    locale.value = language
    setLocaleCookie(language)
    // Room translations are aliases of one route record. Force navigation so
    // Vue Router updates the invite path even when the room code is unchanged.
    await navigateTo({ path: roomPath(language, props.roomCode), force: true })
    return
  }
  await setLocale(language)
}
</script>

<style scoped>
.sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0, 0, 0, 0); white-space: nowrap; }
</style>
