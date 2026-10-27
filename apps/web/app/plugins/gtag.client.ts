import { addGtag, configure, config as updateGtagConfig, consent, event, optOut, optIn } from 'vue-gtag'

const roomPath = (path: string) => /^\/(room|oda|sala)\/[^/]+(?:\/|$)/i.test(path)

const analyticsPath = (path: string) => {
  const room = path.match(/^(\/(?:room|oda|sala))\/[^/]+(?:\/.*)?$/i)
  return room ? `${room[1]}/:roomCode` : path
}

export default defineNuxtPlugin((nuxtApp) => {
  const { enabled, choice, loadSavedChoice } = useAnalyticsConsent()
  if (!enabled.value) return

  const runtimeConfig = useRuntimeConfig()
  const measurementId = String(runtimeConfig.public.googleAnalyticsId || 'G-LF1Z8C7SLC')
  configure({
    tagId: measurementId,
    initMode: 'manual',
    consentMode: 'denied',
    config: {
      send_page_view: false,
      cookie_expires: 60 * 24 * 60 * 60,
      cookie_update: false,
      allow_google_signals: false,
      allow_ad_personalization_signals: false,
    },
  })

  loadSavedChoice()
  let initialized = false
  let initialization: Promise<void> | null = null
  let lastTrackedPath = ''
  const router = nuxtApp.$router

  async function initializeAfterConsent() {
    if (initialized || choice.value !== 'granted') return
    if (!initialization) {
      const path = router.currentRoute.value.path
      const safePath = analyticsPath(path)
      updateGtagConfig({
        page_path: safePath,
        page_location: `${window.location.origin}${safePath}`,
        page_referrer: document.referrer ? new URL(document.referrer).origin : '',
        page_title: roomPath(path) ? 'Move & Mute Room' : document.title,
        send_page_view: false,
      })
      initialization = addGtag().then(() => {
        initialized = true
        consent('update', {
          analytics_storage: 'granted',
          ad_storage: 'denied',
          ad_user_data: 'denied',
          ad_personalization: 'denied',
        })
      }).finally(() => {
        if (!initialized) initialization = null
      })
    }
    await initialization
  }

  function trackPage(path: string) {
    if (choice.value !== 'granted' || path === lastTrackedPath) return
    lastTrackedPath = path
    const safePath = analyticsPath(path)
    const pageTitle = roomPath(path) ? 'Move & Mute Room' : document.title
    const referrerOrigin = document.referrer ? new URL(document.referrer).origin : ''
    updateGtagConfig({
      page_path: safePath,
      page_location: `${window.location.origin}${safePath}`,
      page_referrer: referrerOrigin,
      page_title: pageTitle,
      send_page_view: false,
    })
    event('page_view', {
      page_path: safePath,
      page_location: `${window.location.origin}${safePath}`,
      page_referrer: referrerOrigin,
      page_title: pageTitle,
    })
  }

  router.beforeEach((to) => {
    if (initialized && choice.value === 'granted') {
      const safePath = analyticsPath(to.path)
      updateGtagConfig({
        page_path: safePath,
        page_location: `${window.location.origin}${safePath}`,
        page_referrer: window.location.origin,
        page_title: roomPath(to.path) ? 'Move & Mute Room' : document.title,
        send_page_view: false,
      })
    }
  })

  router.afterEach(async (to, _from, failure) => {
    if (failure || choice.value !== 'granted') return
    await initializeAfterConsent()
    trackPage(to.path)
  })

  watch(choice, async (nextChoice) => {
    if (nextChoice === 'granted') {
      await initializeAfterConsent()
      optIn(measurementId)
      trackPage(router.currentRoute.value.path)
      return
    }

    if (initialized) {
      consent('update', {
        analytics_storage: 'denied',
        ad_storage: 'denied',
        ad_user_data: 'denied',
        ad_personalization: 'denied',
      })
      optOut(measurementId)
      for (const cookie of document.cookie.split(';')) {
        const name = cookie.split('=', 1)[0]?.trim()
        if (name?.startsWith('_ga')) {
          document.cookie = `${name}=; Max-Age=0; path=/; SameSite=Lax; Secure`
          document.cookie = `${name}=; Max-Age=0; path=/; domain=${window.location.hostname}; SameSite=Lax; Secure`
        }
      }
      initialized = false
      initialization = null
      lastTrackedPath = ''
    }
  })

  if (choice.value === 'granted') {
    void initializeAfterConsent().then(() => trackPage(router.currentRoute.value.path))
  }
})
