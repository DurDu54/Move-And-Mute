type AnalyticsChoice = 'unknown' | 'granted' | 'denied'
type AnalyticsSettings = { enabled: boolean, measurementId: string }

const storageKey = 'moveandmute_analytics_consent_v1'
const noticeVersion = '2026-10-27'

export function useAnalyticsConsent() {
  // Public pages are prerendered; their serialized runtime config can be older
  // than the running container's environment. Fail closed until it is fetched.
  const settings = useState<AnalyticsSettings>('analytics-runtime-settings', () => ({ enabled: false, measurementId: '' }))
  const settingsLoaded = useState('analytics-runtime-settings-loaded', () => false)
  const enabled = computed(() => settings.value.enabled)
  const measurementId = computed(() => settings.value.measurementId)
  const choice = useState<AnalyticsChoice>('analytics-consent-choice', () => 'unknown')
  const loaded = useState('analytics-consent-loaded', () => false)

  async function loadRuntimeSettings() {
    if (!import.meta.client || settingsLoaded.value) return
    try {
      const result = await $fetch<AnalyticsSettings>('/analytics-config', {
        credentials: 'omit',
        cache: 'no-store',
        retry: 0,
        timeout: 5000,
      })
      settings.value = {
        enabled: result.enabled === true && /^G-[A-Z0-9]+$/i.test(result.measurementId),
        measurementId: result.measurementId,
      }
    } catch {
      settings.value = { enabled: false, measurementId: '' }
    } finally {
      settingsLoaded.value = true
    }
  }

  function loadSavedChoice() {
    if (!import.meta.client || loaded.value) return
    loaded.value = true
    try {
      const saved = JSON.parse(localStorage.getItem(storageKey) || 'null') as {
        choice?: AnalyticsChoice
        noticeVersion?: string
      } | null
      if (saved?.noticeVersion === noticeVersion && (saved.choice === 'granted' || saved.choice === 'denied')) {
        choice.value = saved.choice
      }
    } catch {
      choice.value = 'unknown'
    }
  }

  function setChoice(next: Exclude<AnalyticsChoice, 'unknown'>) {
    choice.value = next
    loaded.value = true
    try {
      localStorage.setItem(storageKey, JSON.stringify({
        choice: next,
        noticeVersion,
        decidedAt: new Date().toISOString(),
      }))
    } catch {
      // If the browser cannot persist the decision, this session still follows it.
    }
  }

  return { enabled, measurementId, choice, loaded, loadRuntimeSettings, loadSavedChoice, setChoice }
}
