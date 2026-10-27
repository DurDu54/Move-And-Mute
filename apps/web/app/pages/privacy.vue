<template>
  <div>
    <SiteHeader />
    <main class="page-shell info-page privacy-page">
      <NuxtLink class="back-link" :to="localePath('/')">← {{ t('shared.home') }}</NuxtLink>
      <p class="eyebrow">{{ t('shared.privacy') }}</p>
      <h1 class="serif-title">{{ t('privacy.title') }}</h1>
      <p class="page-description">{{ t('privacy.description') }}</p>
      <section class="card privacy-card">
        <h2>{{ t('privacy.draftTitle') }}</h2>
        <p>{{ t('privacy.draftBody') }}</p>
      </section>
    </main>
  </div>
</template>

<script setup lang="ts">
const { t } = useI18n()
const localePath = useLocalePath()
useSeoMeta({ title: () => t('seo.privacyTitle'), description: () => t('privacy.description') })
</script>

<style scoped>
.info-page { padding-top: 36px; }
.info-page > .eyebrow { margin-top: 48px; }
.info-page h1 { margin: 14px 0; font-size: clamp(38px, 5vw, 54px); }
.info-page > .page-description { max-width: 660px; margin-bottom: 34px; }
.privacy-card { max-width: 740px; padding: 28px; }
.privacy-card h2 { margin: 0 0 12px; }
.privacy-card p { color: var(--muted); line-height: 1.65; }
@media (max-width: 560px) { .privacy-card { padding: 20px; } }
</style>
