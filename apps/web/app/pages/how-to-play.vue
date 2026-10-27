<template>
  <div>
    <SiteHeader />
    <main class="page-shell info-page">
      <NuxtLink class="back-link" :to="localePath('/')">← {{ t('shared.home') }}</NuxtLink>
      <p class="eyebrow">{{ t('shared.howToPlay') }}</p>
      <h1 class="serif-title">{{ t('help.title') }}</h1>
      <p class="page-description">{{ t('help.description') }}</p>
      <div class="info-cards">
        <article v-for="(step, index) in steps" :key="step.title" class="card info-card">
          <span class="step-number">0{{ index + 1 }}</span>
          <h2>{{ t(step.title) }}</h2>
          <p>{{ t(step.body) }}</p>
        </article>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
const { t } = useI18n()
const localePath = useLocalePath()
const steps = [
  { title: 'help.steps.createTitle', body: 'help.steps.createBody' },
  { title: 'help.steps.inviteTitle', body: 'help.steps.inviteBody' },
  { title: 'help.steps.solveTitle', body: 'help.steps.solveBody' },
]
useSeoMeta({ title: () => t('seo.helpTitle'), description: () => t('help.description') })
</script>

<style scoped>
.info-page { padding-top: 36px; }
.info-page > .eyebrow { margin-top: 48px; }
.info-page h1 { margin: 14px 0; font-size: clamp(38px, 5vw, 54px); }
.info-page > .page-description { max-width: 660px; margin-bottom: 34px; }
.info-cards { display: grid; grid-template-columns: repeat(3, 1fr); gap: 16px; }
.info-card { padding: 24px; }
.step-number { color: var(--green); font-size: 12px; font-weight: 700; }
.info-card h2 { margin: 20px 0 8px; font-size: 19px; }
.info-card p { margin: 0; color: var(--muted); font-size: 14px; line-height: 1.6; }
@media (max-width: 720px) { .info-cards { grid-template-columns: 1fr; } .info-card { padding: 20px; } }
</style>
