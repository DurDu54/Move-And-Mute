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
        <h2>{{ t('privacy.analyticsSectionTitle') }}</h2>
        <p>{{ analyticsNotice }}</p>
        <div v-if="analytics.enabled.value" class="analytics-settings">
          <h3>{{ t('privacy.analyticsSettingsTitle') }}</h3>
          <p>{{ consentStatus }}</p>
          <div class="analytics-settings__actions">
            <button type="button" class="analytics-settings__button" @click="analytics.setChoice('granted')">
              {{ t('privacy.analyticsAccept') }}
            </button>
            <button type="button" class="analytics-settings__button analytics-settings__button--secondary" @click="analytics.setChoice('denied')">
              {{ t('privacy.analyticsDecline') }}
            </button>
          </div>
        </div>
        <h2>{{ t('privacy.accessLogsSectionTitle') }}</h2>
        <p>{{ ipLogNotice }}</p>
      </section>
    </main>
  </div>
</template>

<script setup lang="ts">
const { t } = useI18n()
const localePath = useLocalePath()
const analyticsNotice = computed(() => t('privacy.analyticsNotice'))
const ipLogNotice = computed(() => t('privacy.ipLogNotice'))
const analytics = useAnalyticsConsent()
const consentStatus = computed(() => {
  if (analytics.choice.value === 'granted') return t('privacy.analyticsGranted')
  if (analytics.choice.value === 'denied') return t('privacy.analyticsDenied')
  return t('privacy.analyticsUnknown')
})
onMounted(analytics.loadSavedChoice)
usePublicSeo({ title: () => t('seo.privacyTitle'), description: () => t('privacy.description') })
</script>

<style scoped>
.info-page { padding-top: 36px; }
.info-page > .eyebrow { margin-top: 48px; }
.info-page h1 { margin: 14px 0; font-size: clamp(38px, 5vw, 54px); }
.info-page > .page-description { max-width: 660px; margin-bottom: 34px; }
.privacy-card { max-width: 740px; padding: 28px; }
.privacy-card h2 { margin: 0 0 12px; }
.privacy-card p { color: var(--muted); line-height: 1.65; }
.analytics-settings { margin: 24px 0; padding: 18px; border: 1px solid rgba(38, 49, 48, .14); border-radius: 14px; }
.analytics-settings h3 { margin: 0 0 8px; }
.analytics-settings__actions { display: flex; flex-wrap: wrap; gap: 10px; }
.analytics-settings__button { min-height: 40px; padding: 0 14px; border: 1px solid #284441; border-radius: 999px; background: #284441; color: #fff; font: inherit; font-weight: 650; cursor: pointer; }
.analytics-settings__button--secondary { background: transparent; color: #284441; }
.analytics-settings__button:focus-visible { outline: 3px solid #c88652; outline-offset: 3px; }
@media (max-width: 560px) { .privacy-card { padding: 20px; } }
</style>
