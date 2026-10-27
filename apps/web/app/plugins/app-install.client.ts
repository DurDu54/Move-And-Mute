type InstallPromptEvent = Event & {
  prompt: () => Promise<void>
  userChoice: Promise<{ outcome: 'accepted' | 'dismissed' }>
}

export default defineNuxtPlugin(() => {
  const available = ref(false)
  const busy = ref(false)
  const failed = ref(false)
  const displayMode = window.matchMedia('(display-mode: standalone)')
  const iosStandalone = () => Boolean((navigator as Navigator & { standalone?: boolean }).standalone)
  const installed = ref(displayMode.matches || iosStandalone())
  const ios = /iPad|iPhone|iPod/.test(navigator.userAgent)
    || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1)
  let pendingPrompt: InstallPromptEvent | null = null

  function onPrompt(event: Event) {
    event.preventDefault()
    pendingPrompt = event as InstallPromptEvent
    available.value = true
    failed.value = false
  }

  function onInstalled() {
    installed.value = true
    available.value = false
    pendingPrompt = null
  }

  function onDisplayModeChange() {
    installed.value = displayMode.matches || iosStandalone()
  }

  async function install() {
    if (!pendingPrompt || busy.value) return
    const prompt = pendingPrompt
    pendingPrompt = null
    available.value = false
    busy.value = true
    failed.value = false
    try {
      // This stays in the button's user gesture; do not delay it with other work.
      await prompt.prompt()
      if ((await prompt.userChoice).outcome === 'accepted') onInstalled()
    } catch {
      failed.value = true
    } finally {
      busy.value = false
    }
  }

  window.addEventListener('beforeinstallprompt', onPrompt)
  window.addEventListener('appinstalled', onInstalled)
  displayMode.addEventListener('change', onDisplayModeChange)

  if (import.meta.hot) {
    import.meta.hot.dispose(() => {
      window.removeEventListener('beforeinstallprompt', onPrompt)
      window.removeEventListener('appinstalled', onInstalled)
      displayMode.removeEventListener('change', onDisplayModeChange)
    })
  }

  return { provide: { appInstall: { available, busy, failed, installed, ios, install } } }
})
