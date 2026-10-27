export type GuestLocale = 'tr' | 'en' | 'es'
export type LastRoom = { code: string; locale: GuestLocale }

const nicknameKey = 'moveandmute_guest_nickname'
const lastRoomKey = 'moveandmute_last_room'

export function useGuestPreferences() {
  const nickname = useState('guest-nickname', () => '')
  const lastRoom = useState<LastRoom | null>('guest-last-room', () => null)
  const isLoaded = useState('guest-preferences-loaded', () => false)

  function load() {
    if (!import.meta.client || isLoaded.value) return
    isLoaded.value = true

    try {
      const savedNickname = localStorage.getItem(nicknameKey)?.trim()
      if (savedNickname) nickname.value = savedNickname.slice(0, 24)

      const savedRoom = localStorage.getItem(lastRoomKey)
      if (savedRoom) {
        const parsed = JSON.parse(savedRoom) as Partial<LastRoom>
        if (typeof parsed.code === 'string' && /^[A-Z0-9]{6}$/.test(parsed.code) &&
            (parsed.locale === 'tr' || parsed.locale === 'en' || parsed.locale === 'es')) {
          lastRoom.value = { code: parsed.code, locale: parsed.locale }
        }
      }
    } catch {
      // Ignore invalid or unavailable browser storage and keep this session usable.
    }
  }

  function rememberNickname(value: string) {
    const normalized = value.trim().slice(0, 24)
    if (!normalized) return
    nickname.value = normalized
    if (import.meta.client) {
      try { localStorage.setItem(nicknameKey, normalized) } catch { /* Storage may be disabled. */ }
    }
  }

  function rememberRoom(code: string, language: GuestLocale) {
    const normalized = code.trim().toUpperCase()
    if (!/^[A-Z0-9]{6}$/.test(normalized)) return
    lastRoom.value = { code: normalized, locale: language }
    if (import.meta.client) {
      try { localStorage.setItem(lastRoomKey, JSON.stringify(lastRoom.value)) } catch { /* Storage may be disabled. */ }
    }
  }

  return { nickname, lastRoom, load, rememberNickname, rememberRoom }
}
