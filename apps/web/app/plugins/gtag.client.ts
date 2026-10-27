import { addGtag, configure, config as updateGtagConfig, consent, event, optOut, optIn } from 'vue-gtag'

const roomPath = (path: string) => /^\/(room|oda|sala)\/[^/]+(?:\/|$)/i.test(path)

const analyticsPath = (path: string) => {
  const room = path.match(/^(\/(?:room|oda|sala))\/[^/]+(?:\/.*)?$/i)
  return room ? room[1] + '/:roomCode' : path
}

export default defineNuxtPlugin((nuxtApp) => {
  const { enabled, measurementId, choice, loadRuntimeSettings, loadSavedChoice } = useAnalyticsConsent()
  const router = nuxtApp.$router
  let configured = false
  let initialized = false
  let active = false
  let initialization: Promise<void> | null = null
  let lastTrackedPath = ''
  const hasConsent = () => enabled.value && choice.value === 'granted'

  function pageContext(path: string) {
    const safePath = analyticsPath(path)
    return {
      page_path: safePath,
      page_location: window.location.origin + safePath,
      page_referrer: document.referrer ? new URL(document.referrer).origin : '',
      page_title: roomPath(path) ? 'Move & Mute Room' : document.title,
    }
  }

  async function activateAfterConsent() {
    if (!hasConsent()) return false
    if (!configured) {
      configure({
        tagId: measurementId.value,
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
      configured = true
    }
    if (!initialized) {
      if (!initialization) {
        updateGtagConfig({ ...pageContext(router.currentRoute.value.path), send_page_view: false })
        initialization = addGtag().then(() => { initialized = true }).finally(() => { initialization = null })
      }
      try {
        await initialization
      } catch {
        return false
      }
    }
    // The user may withdraw consent while the external script is loading.
    if (!hasConsent()) return false
    if (!active) {
      consent('update', { analytics_storage: 'granted', ad_storage: 'denied', ad_user_data: 'denied', ad_personalization: 'denied' })
      optIn(measurementId.value)
      active = true
    }
    return true
  }

  function trackPage(path: string) {
    if (!hasConsent() || !active || path === lastTrackedPath) return
    lastTrackedPath = path
    const context = pageContext(path)
    updateGtagConfig({ ...context, send_page_view: false })
    event('page_view', context)
  }

  function withdrawConsent() {
    active = false
    lastTrackedPath = ''
    if (!configured) return
    optOut(measurementId.value)
    consent('update', { analytics_storage: 'denied', ad_storage: 'denied', ad_user_data: 'denied', ad_personalization: 'denied' })
    for (const cookie of document.cookie.split(';')) {
      const name = cookie.split('=', 1)[0]?.trim()
      if (!name?.startsWith('_ga')) continue
      const expired = name + '=; Max-Age=0; path=/; SameSite=Lax' + (window.location.protocol === 'https:' ? '; Secure' : '')
      document.cookie = expired
      const domainParts = window.location.hostname.split('.')
      for (let index = 0; index < domainParts.length - 1; index++) {
        document.cookie = expired + '; domain=' + domainParts.slice(index).join('.')
      }
    }
  }

  router.beforeEach((to) => {
    if (initialized && active && hasConsent()) {
      updateGtagConfig({ ...pageContext(to.path), page_referrer: window.location.origin, send_page_view: false })
    }
  })

  router.afterEach(async (to, _from, failure) => {
    if (!failure && await activateAfterConsent()) trackPage(to.path)
  })

  watch([enabled, choice], async () => {
    if (!hasConsent()) {
      withdrawConsent()
      return
    }
    if (await activateAfterConsent()) trackPage(router.currentRoute.value.path)
  }, { immediate: true })

  loadSavedChoice()
  // Do not delay mounting the game while fetching a frontend feature setting.
  void loadRuntimeSettings()
})
