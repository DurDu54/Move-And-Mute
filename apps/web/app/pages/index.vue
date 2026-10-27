<template>
  <div>
    <SiteHeader />
    <main class="home-layout page-shell">
      <section class="home-copy">
        <p class="eyebrow">{{ t('home.eyebrow') }}</p>
        <h1 class="serif-title home-title">{{ t('home.title') }}</h1>
        <p class="home-description">{{ t('home.description') }}</p>

        <NuxtLink v-if="lastRoom" class="last-room-card card" :to="lastRoomPath">
          <span class="last-room-mark" aria-hidden="true">↗</span>
          <span class="last-room-copy"><strong>{{ t('home.lastRoomTitle') }}</strong><span>{{ t('home.lastRoomDescription', { code: lastRoom.code }) }}</span></span>
          <span class="last-room-action">{{ t('home.lastRoomAction') }}　→</span>
        </NuxtLink>

        <form class="guest-form" @submit.prevent="goToCreate">
          <label class="form-label" for="guest-name">{{ t('home.nickname') }}</label>
          <input id="guest-name" v-model="nickname" class="form-control" maxlength="24" autocomplete="nickname" :placeholder="t('home.nicknamePlaceholder')">
          <p class="form-help">{{ t('home.nicknameHint') }}</p>

          <article class="create-card card">
            <div class="create-card-copy">
              <span class="create-icon" aria-hidden="true">✣</span>
              <div>
                <h2>{{ t('home.createTitle') }}</h2>
                <p>{{ t('home.createDescription') }}</p>
              </div>
            </div>
            <button class="btn btn-primary btn-block" type="submit">＋ {{ t('home.createButton') }}</button>
          </article>
        </form>

        <form class="join-form" @submit.prevent="joinRoom">
          <label class="form-label" for="room-code">{{ t('home.joinTitle') }}</label>
          <div class="join-form-row">
            <input id="room-code" v-model="roomCode" class="form-control" maxlength="8" autocomplete="off" :placeholder="t('home.codePlaceholder')">
            <button class="btn" type="submit">{{ t('home.joinButton') }} <span aria-hidden="true">→</span></button>
          </div>
        </form>
        <AppInstall />
      </section>

      <aside class="home-preview card-muted" :aria-label="t('home.previewLabel')">
        <div class="preview-heading"><span>{{ t('home.previewCaption') }}</span><span class="sun-icon" aria-hidden="true">☼</span></div>
        <PuzzleArtwork class="home-art" scene="forest" :high-resolution="true" :show-grid="false" :alt="t('home.previewAlt')" />
        <div class="piece-row" aria-hidden="true">
          <span class="piece piece-one" />
          <span class="piece piece-two" />
          <span class="piece piece-three" />
        </div>
        <p class="preview-note">{{ t('home.previewNote') }}</p>
      </aside>
    </main>

    <footer class="page-footer page-shell">
      <span>{{ t('shared.guestNote') }}</span>
      <nav class="footer-languages" :aria-label="t('shared.language')">
        <NuxtLink v-for="item in languageOptions" :key="item.code" :class="{ active: locale === item.code }" :to="switchLocalePath(item.code)">{{ item.name }}</NuxtLink>
      </nav>
      <div class="footer-links"><NuxtLink :to="localePath('how-to-play')">{{ t('shared.howToPlay') }}</NuxtLink><NuxtLink :to="localePath('privacy')">{{ t('shared.privacy') }}</NuxtLink></div>
    </footer>
  </div>
</template>

<script setup lang="ts">
const { t, locale } = useI18n()
const localePath = useLocalePath()
const switchLocalePath = useSwitchLocalePath()
const guestPreferences = useGuestPreferences()
const { nickname, lastRoom } = guestPreferences
const roomCode = ref('')
const lastRoomPath = computed(() => {
  if (!lastRoom.value) return localePath('/')
  const segment = locale.value === 'tr' ? 'oda' : locale.value === 'es' ? 'sala' : 'room'
  return `/${segment}/${encodeURIComponent(lastRoom.value.code)}`
})
const languageOptions = [
  { code: 'tr', name: 'Türkçe' },
  { code: 'en', name: 'English' },
  { code: 'es', name: 'Español' },
]

usePublicSeo({ title: () => t('seo.homeTitle'), description: () => t('seo.homeDescription') })

onMounted(guestPreferences.load)

function goToCreate() {
  guestPreferences.rememberNickname(nickname.value)
  navigateTo(localePath('create-room'))
}

function joinRoom() {
  const code = roomCode.value.trim().toUpperCase()
  if (!code) return
  guestPreferences.rememberNickname(nickname.value)
  navigateTo({ path: localePath('join'), query: { code } })
}
</script>

<style scoped>
.home-layout { display: grid; grid-template-columns: minmax(410px, .95fr) minmax(480px, 1.05fr); align-items: center; gap: clamp(48px, 6vw, 84px); padding-top: 64px; }
.home-copy { max-width: 560px; padding: 0 0 6px; }
.home-title { max-width: 560px; margin: 20px 0 16px; font-size: clamp(42px, 5vw, 58px); line-height: 1.12; }
.home-description { max-width: 470px; margin: 0 0 30px; color: var(--muted); font-size: 16px; line-height: 1.5; }
.last-room-card { display: grid; grid-template-columns: auto minmax(0, 1fr) auto; align-items: center; gap: 14px; max-width: 560px; margin: -12px 0 24px; padding: 15px 17px; color: var(--ink); text-decoration: none; }
.last-room-mark { display: grid; place-items: center; width: 38px; height: 38px; border-radius: 12px; color: var(--green); background: var(--green-soft); font-size: 21px; }
.last-room-copy { display: grid; gap: 4px; }
.last-room-copy > span { color: var(--muted); font-size: 12px; }
.last-room-action { color: var(--green); font-size: 12px; font-weight: 700; }
.last-room-card:hover { border-color: var(--green); transform: translateY(-1px); }
.guest-form { max-width: 560px; }
.create-card { margin-top: 28px; padding: 22px 24px 20px; }
.create-card-copy { display: flex; align-items: center; gap: 14px; margin-bottom: 18px; }
.create-card h2 { margin: 0; font-size: 18px; }
.create-card p { margin: 5px 0 0; color: var(--muted); font-size: 13px; }
.create-icon { display: grid; place-items: center; width: 28px; color: var(--green); font-size: 24px; }
.join-form { max-width: 560px; margin-top: 28px; }
.join-form-row { display: grid; grid-template-columns: minmax(0, 1fr) auto; gap: 10px; }
.home-preview { width: 100%; padding: 34px 32px 28px; border-radius: 28px; }
.preview-heading { display: flex; align-items: center; justify-content: space-between; margin-bottom: 20px; color: var(--muted); font-size: 13px; }
.sun-icon { color: #9b742c; font-size: 23px; }
.home-art { width: 100%; box-shadow: 0 12px 24px #27352d12; }
.home-preview .piece-row { position: relative; height: 108px; margin: 0 8px; padding: 0; }
.home-preview .piece { position: absolute; width: 76px; height: 70px; border: 0; border-radius: 0; background-image: url('/images/puzzles/alpine-lake-hd.jpg'); background-repeat: no-repeat; background-size: 310% 310%; filter: drop-shadow(0 5px 4px #263a2c33); }
.piece-one { left: 13%; top: 19px; background-position: 8% 38%; transform: rotate(-13deg); }
.piece-two { left: 47%; top: 30px; background-position: 52% 67%; transform: rotate(9deg); }
.piece-three { right: 8%; top: 12px; background-position: 92% 24%; transform: rotate(17deg); }
.home-preview .piece-one { clip-path: polygon(0 0, 34% 0, 34% 16%, 42% 24%, 56% 24%, 64% 16%, 64% 0, 100% 0, 100% 38%, 84% 38%, 76% 46%, 76% 60%, 84% 68%, 100% 68%, 100% 100%, 61% 100%, 61% 83%, 53% 75%, 39% 75%, 31% 83%, 31% 100%, 0 100%); }
.home-preview .piece-two { clip-path: polygon(0 0, 43% 0, 43% 15%, 51% 23%, 65% 23%, 73% 15%, 73% 0, 100% 0, 100% 33%, 83% 33%, 75% 41%, 75% 55%, 83% 63%, 100% 63%, 100% 100%, 0 100%, 0 69%, 15% 69%, 23% 61%, 23% 47%, 15% 39%, 0 39%); }
.home-preview .piece-three { clip-path: polygon(0 0, 37% 0, 37% 16%, 45% 24%, 59% 24%, 67% 16%, 67% 0, 100% 0, 100% 100%, 71% 100%, 71% 84%, 63% 76%, 49% 76%, 41% 84%, 41% 100%, 0 100%, 0 64%, 16% 64%, 24% 56%, 24% 42%, 16% 34%, 0 34%); }
.preview-note { margin: 10px 0 0; color: var(--muted); text-align: center; font-size: 13px; }
.footer-links { display: flex; gap: 18px; }
.footer-links a:hover { color: var(--green); }
@media (max-width: 950px) {
  .home-layout { grid-template-columns: 1fr; max-width: 640px; gap: 36px; padding-top: 42px; }
  .home-copy { max-width: none; }
  .home-preview { padding: 24px; }
}
@media (max-width: 560px) {
  .home-layout { padding-top: 32px; }
  .home-title { margin-top: 15px; font-size: 43px; }
  .home-description { margin-bottom: 24px; font-size: 14px; }
  .last-room-card { grid-template-columns: auto minmax(0, 1fr); gap: 10px; margin-top: -8px; padding: 12px; }
  .last-room-action { grid-column: 2; }
  .create-card { padding: 18px; }
  .join-form-row { grid-template-columns: 1fr; }
  .home-preview { padding: 18px; border-radius: 20px; }
  .footer-languages { order: 3; width: 100%; }
  .footer-links { gap: 12px; }
}
</style>
