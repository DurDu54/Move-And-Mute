type AnalyticsChoice = 'unknown' | 'granted' | 'denied'

const storageKey = 'moveandmute_analytics_consent_v1'
const noticeVersion = '2026-10-27'

export function useAnalyticsConsent() {
  const runtimeConfig = useRuntimeConfig()
  const enabled = computed(() => runtimeConfig.public.googleAnalyticsEnabled === true
    || runtimeConfig.public.googleAnalyticsEnabled === 'true')
  const choice = useState<AnalyticsChoice>('analytics-consent-choice', () => 'unknown')
  const loaded = useState('analytics-consent-loaded', () => false)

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

  return { enabled, choice, loaded, loadSavedChoice, setChoice }
}
