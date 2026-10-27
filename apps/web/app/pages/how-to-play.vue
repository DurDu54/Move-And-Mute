<template>
  <div>
    <SiteHeader />
    <main class="page-shell info-page">
      <NuxtLink class="back-link" :to="localePath('/')">← {{ t('shared.home') }}</NuxtLink>
      <p class="eyebrow">{{ t('shared.howToPlay') }}</p>
      <section class="help-hero">
        <div class="help-hero__copy">
          <span class="help-hero__mark" aria-hidden="true">✣</span>
          <h1 class="serif-title">{{ t('help.title') }}</h1>
          <p class="page-description">{{ t('help.description') }}</p>
        </div>
        <div class="help-hero__note card-muted">
          <span aria-hidden="true">☼</span>
          <p>{{ t('help.heroNote') }}</p>
        </div>
      </section>

      <section class="help-section" aria-labelledby="help-start-title">
        <div class="section-intro">
          <p class="eyebrow">{{ t('help.startEyebrow') }}</p>
          <h2 id="help-start-title">{{ t('help.startTitle') }}</h2>
        </div>
        <div class="info-cards">
        <article v-for="(step, index) in steps" :key="step.title" class="card info-card">
          <div class="step-topline"><span class="step-number">0{{ index + 1 }}</span><span class="step-spark" aria-hidden="true">✳</span></div>
          <h3>{{ t(step.title) }}</h3>
          <p>{{ t(step.body) }}</p>
        </article>
        </div>
      </section>

      <section class="help-section help-features" aria-labelledby="help-features-title">
        <div class="section-intro">
          <p class="eyebrow">{{ t('help.featuresEyebrow') }}</p>
          <h2 id="help-features-title">{{ t('help.featuresTitle') }}</h2>
          <p>{{ t('help.featuresDescription') }}</p>
        </div>
        <div class="feature-grid">
          <article v-for="feature in features" :key="feature.title" class="feature-card card">
            <span class="feature-icon" aria-hidden="true">{{ feature.icon }}</span>
            <div><h3>{{ t(feature.title) }}</h3><p>{{ t(feature.body) }}</p></div>
          </article>
        </div>
      </section>

      <section class="help-cta card-muted">
        <div><p class="eyebrow">{{ t('help.readyEyebrow') }}</p><h2>{{ t('help.readyTitle') }}</h2><p>{{ t('help.readyDescription') }}</p></div>
        <div class="help-cta__actions">
          <NuxtLink class="btn btn-primary" :to="localePath('create-room')">{{ t('home.createButton') }} <span aria-hidden="true">→</span></NuxtLink>
          <NuxtLink class="btn" :to="localePath('join')">{{ t('home.joinButton') }}</NuxtLink>
        </div>
      </section>

      <section class="card analytics-help">
        <h2>{{ t('privacy.analyticsSettingsTitle') }}</h2>
        <p>{{ t('privacy.analyticsHelp') }}</p>
        <NuxtLink :to="localePath('/privacy')">{{ t('privacy.analyticsDetails') }}</NuxtLink>
      </section>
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
const features = [
  { icon: '↻', title: 'help.features.resumeTitle', body: 'help.features.resumeBody' },
  { icon: '♫', title: 'help.features.chatTitle', body: 'help.features.chatBody' },
  { icon: '⌕', title: 'help.features.boardTitle', body: 'help.features.boardBody' },
  { icon: '✣', title: 'help.features.nextTitle', body: 'help.features.nextBody' },
  { icon: '⚑', title: 'help.features.careTitle', body: 'help.features.careBody' },
  { icon: '☺', title: 'help.features.guestTitle', body: 'help.features.guestBody' },
]
usePublicSeo({
  title: () => t('seo.helpTitle'),
  description: () => t('help.description'),
})
</script>

<style scoped>
.info-page { padding-top: 36px; }
.info-page > .eyebrow { margin-top: 48px; }
.help-hero { display: grid; grid-template-columns: minmax(0, 1fr) minmax(240px, .46fr); align-items: end; gap: 30px; margin: 44px 0 58px; }
.help-hero__copy { max-width: 700px; }
.help-hero__mark { display: grid; place-items: center; width: 46px; height: 46px; border-radius: 15px; background: var(--green-soft); color: var(--green); font-size: 27px; }
.help-hero h1 { margin: 18px 0 12px; font-size: clamp(40px, 5.2vw, 62px); line-height: 1.08; }
.help-hero .page-description { max-width: 620px; font-size: 17px; }
.help-hero__note { display: flex; align-items: flex-start; gap: 12px; padding: 19px 20px; color: var(--green); }
.help-hero__note > span { font-size: 21px; }
.help-hero__note p { margin: 0; color: var(--ink); font-size: 14px; line-height: 1.55; }
.help-section { margin: 0 0 58px; }
.section-intro { max-width: 650px; margin-bottom: 22px; }
.section-intro .eyebrow, .help-cta .eyebrow { margin: 0 0 9px; }
.section-intro h2, .help-cta h2 { margin: 0; font-size: clamp(25px, 3vw, 34px); letter-spacing: -.035em; }
.section-intro > p:last-child { margin: 9px 0 0; color: var(--muted); line-height: 1.55; }
.info-cards { display: grid; grid-template-columns: repeat(3, 1fr); gap: 16px; }
.info-card { min-height: 218px; padding: 23px; }
.step-topline { display: flex; align-items: center; justify-content: space-between; }
.step-number { color: var(--green); font-size: 12px; font-weight: 750; letter-spacing: .08em; }
.step-spark { color: #a57d3a; font-size: 21px; }
.info-card h3, .feature-card h3 { margin: 22px 0 8px; font-size: 18px; letter-spacing: -.02em; }
.info-card p, .feature-card p { margin: 0; color: var(--muted); font-size: 14px; line-height: 1.65; }
.feature-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 14px; }
.feature-card { display: flex; align-items: flex-start; gap: 14px; min-height: 162px; padding: 20px; }
.feature-icon { display: grid; flex: 0 0 39px; place-items: center; width: 39px; height: 39px; border-radius: 13px; background: var(--green-soft); color: var(--green); font-size: 18px; }
.feature-card h3 { margin: 2px 0 7px; font-size: 16px; }
.help-cta { display: flex; align-items: center; justify-content: space-between; gap: 24px; margin: 0 0 22px; padding: 27px; }
.help-cta > div:first-child { max-width: 540px; }
.help-cta > div:first-child > p:last-child { margin: 8px 0 0; color: var(--muted); line-height: 1.55; }
.help-cta__actions { display: flex; flex-wrap: wrap; gap: 10px; }
.analytics-help { margin-top: 0; padding: 22px 24px; }
.analytics-help h2 { margin: 0 0 8px; font-size: 19px; }
.analytics-help p { color: var(--muted); line-height: 1.6; }
@media (max-width: 900px) { .feature-grid { grid-template-columns: repeat(2, 1fr); } }
@media (max-width: 720px) { .help-hero { grid-template-columns: 1fr; gap: 20px; margin: 32px 0 44px; } .info-cards, .feature-grid { grid-template-columns: 1fr; } .info-card { min-height: auto; padding: 20px; } .help-section { margin-bottom: 44px; } .feature-card { min-height: auto; } .help-cta { align-items: flex-start; flex-direction: column; padding: 22px; } .help-cta__actions { width: 100%; } .help-cta__actions .btn { flex: 1 1 160px; } }
</style>
