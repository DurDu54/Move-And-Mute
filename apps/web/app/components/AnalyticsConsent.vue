<template>
  <aside v-if="enabled && loaded && choice === 'unknown'" class="analytics-consent" role="region" aria-labelledby="analytics-consent-title">
    <div class="analytics-consent__copy">
      <h2 id="analytics-consent-title">{{ t('privacy.analyticsTitle') }}</h2>
      <p>{{ t('privacy.analyticsPrompt') }}</p>
      <NuxtLink :to="localePath('/privacy')" class="analytics-consent__link">
        {{ t('privacy.analyticsDetails') }}
      </NuxtLink>
    </div>
    <div class="analytics-consent__actions">
      <button class="analytics-consent__button analytics-consent__button--secondary" @click="setChoice('denied')">
        {{ t('privacy.analyticsContinueWithout') }}
      </button>
      <button class="analytics-consent__button" @click="setChoice('granted')">
        {{ t('privacy.analyticsAccept') }}
      </button>
    </div>
  </aside>
</template>

<script setup lang="ts">
const { t } = useI18n()
const localePath = useLocalePath()
const { enabled, choice, loaded, loadSavedChoice, setChoice } = useAnalyticsConsent()

onMounted(loadSavedChoice)
</script>

<style scoped>
.analytics-consent {
  position: fixed;
  z-index: 1000;
  right: max(18px, env(safe-area-inset-right));
  bottom: max(18px, env(safe-area-inset-bottom));
  left: max(18px, env(safe-area-inset-left));
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 24px;
  max-width: 980px;
  margin-inline: auto;
  padding: 20px 22px;
  border: 1px solid rgba(38, 49, 48, .14);
  border-radius: 18px;
  background: #fffdf8;
  box-shadow: 0 14px 48px rgba(23, 35, 33, .2);
  color: #253432;
}
.analytics-consent__copy h2 { margin: 0 0 6px; font-size: 1rem; }
.analytics-consent__copy p { margin: 0; color: #556461; font-size: .9rem; line-height: 1.45; }
.analytics-consent__link { display: inline-block; margin-top: 6px; color: #284441; font-size: .88rem; }
.analytics-consent__actions { display: flex; flex: 0 0 auto; gap: 10px; }
.analytics-consent__button { min-height: 42px; padding: 0 16px; border: 1px solid #284441; border-radius: 999px; background: #284441; color: white; font: inherit; font-weight: 650; cursor: pointer; }
.analytics-consent__button--secondary { background: transparent; color: #284441; }
.analytics-consent__button:focus-visible { outline: 3px solid #c88652; outline-offset: 3px; }
@media (max-width: 680px) {
  .analytics-consent { align-items: stretch; flex-direction: column; gap: 14px; }
  .analytics-consent__actions { display: grid; grid-template-columns: 1fr 1fr; }
  .analytics-consent__button { padding-inline: 10px; }
}
</style>
