<template>
  <div>
    <SiteHeader />
    <main class="page-shell join-page">
      <div class="page-intro">
        <h1 class="page-title">{{ t('join.title') }}</h1>
        <p class="page-description">{{ t('join.description') }}</p>
      </div>
      <div class="join-layout">
        <form class="card join-card" @submit.prevent="submitJoin">
          <button class="close-button" type="button" :aria-label="t('shared.close')" @click="navigateTo(localePath('/'))">×</button>
          <h2>{{ t('join.cardTitle') }}</h2>
          <p class="muted">{{ t('join.cardDescription') }}</p>
          <label class="form-label" for="join-nickname">{{ t('home.nickname') }}</label>
          <input id="join-nickname" v-model="nickname" class="form-control" maxlength="24">
          <label class="form-label" for="join-code">{{ t('join.code') }}</label>
          <input id="join-code" v-model="code" class="form-control code-input" maxlength="8" autocomplete="off">
          <p class="form-help">{{ t('join.codeHint') }}</p>
          <div v-if="code.trim()" class="room-preview">
            <PuzzleArtwork scene="forest" :show-grid="false" :alt="t('scenes.lake')" />
            <div><strong>{{ roomName }}</strong><span>{{ roomSummary }}</span></div>
          </div>
          <button class="btn btn-primary btn-block" type="submit" :disabled="!code.trim() || isFull">→　{{ t('join.joinButton') }}</button>
          <p v-if="isFull" class="form-error" role="status">{{ t('join.fullInline') }}</p>
        </form>
        <aside class="card full-room-card">
          <div class="full-icon">♧</div>
          <h2>{{ isFull ? t('join.fullTitle') : t('join.statusTitle') }}</h2>
          <p class="muted">{{ isFull ? t('join.fullDescription', { roomName }) : t('join.statusDescription') }}</p>
          <div class="room-summary-box"><strong>{{ roomName }} · {{ code || 'MOLA24' }}</strong><span>{{ roomPlayers }}</span><span>{{ roomGame }}</span></div>
          <p class="muted">{{ isFull ? t('join.fullHelp') : t('join.statusHelp') }}</p>
          <button v-if="isFull" class="btn btn-block" type="button" @click="code = 'MOLA24'">⟳　{{ t('join.retry') }}</button>
          <button class="btn btn-primary btn-block" type="button" @click="navigateTo(localePath('/'))">{{ t('join.homeButton') }}</button>
        </aside>
      </div>
      <p class="prototype-note">{{ t('join.prototypeNote') }}</p>
    </main>
  </div>
</template>

<script setup lang="ts">
const route = useRoute()
const { t, locale } = useI18n()
const localePath = useLocalePath()
const guestPreferences = useGuestPreferences()
const { nickname } = guestPreferences
const code = ref(String(route.query.code ?? '').trim().toUpperCase())
const isFull = computed(() => code.value.trim().toUpperCase().startsWith('FULL'))
const roomName = computed(() => t('join.sampleRoom'))
const roomPlayers = computed(() => isFull.value ? t('join.fullPlayers') : t('join.samplePlayers'))
const roomGame = computed(() => t('join.gameSummary'))
const roomSummary = computed(() => `${isFull.value ? '4 / 4' : '3 / 4'} ${t('shared.players')} · ${t('geometry.classic')} · 96 ${t('shared.pieces')}`)

usePublicSeo({ title: () => t('seo.joinTitle'), description: () => t('seo.joinDescription'), indexable: false })

onMounted(guestPreferences.load)

function submitJoin() {
  if (!code.value.trim() || isFull.value) return
  guestPreferences.rememberNickname(nickname.value)
  const segment = locale.value === 'tr' ? 'oda' : locale.value === 'es' ? 'sala' : 'room'
  navigateTo(`/${segment}/${encodeURIComponent(code.value.trim().toUpperCase())}`)
}
</script>

<style scoped>
.join-page { padding-top: 48px; padding-bottom: 24px; }
.page-intro { margin-bottom: 26px; }
.join-layout { display: grid; grid-template-columns: 1fr 1fr; align-items: start; gap: 28px; }
.join-card, .full-room-card { position: relative; padding: 28px; }
.join-card h2, .full-room-card h2 { margin: 0; font-size: 23px; letter-spacing: -.03em; }
.join-card > p { margin: 9px 0 20px; font-size: 13px; line-height: 1.5; }
.join-card .form-label:not(:first-of-type) { margin-top: 18px; }
.code-input { text-transform: uppercase; letter-spacing: .08em; }
.room-preview { display: flex; align-items: center; gap: 12px; margin: 17px 0; padding: 10px; border-radius: 13px; background: var(--surface-muted); }
.room-preview .puzzle-art { width: 72px; flex: none; aspect-ratio: 1.2; }
.room-preview div { display: grid; gap: 5px; font-size: 12px; }
.room-preview span { color: var(--muted); }
.close-button { position: absolute; top: 18px; right: 18px; width: 34px; height: 34px; border: 0; border-radius: 50%; background: transparent; color: var(--muted); font-size: 25px; cursor: pointer; }
.close-button:hover { background: var(--page); }
.full-room-card { display: flex; flex-direction: column; gap: 14px; }
.full-icon { width: 50px; height: 50px; display: grid; place-items: center; border-radius: 15px; color: var(--amber); background: var(--amber-soft); font-size: 25px; }
.full-room-card p { margin: 0; font-size: 13px; line-height: 1.5; }
.room-summary-box { display: grid; gap: 7px; padding: 18px; border-radius: 14px; background: var(--surface-muted); font-size: 13px; }
.room-summary-box span { color: var(--muted); }
.prototype-note { margin: 15px 0 0; color: var(--muted); text-align: center; font-size: 11px; }
@media (max-width: 720px) { .join-page { padding-top: 32px; } .join-layout { grid-template-columns: 1fr; gap: 16px; } .join-card, .full-room-card { padding: 21px; } .join-card h2, .full-room-card h2 { font-size: 20px; } }
</style>
