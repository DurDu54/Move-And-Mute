export function useMoveAndMuteApi() {
  const config = useRuntimeConfig()
  const base = String(config.public.apiBase).replace(/\/$/, '')

  function request<T>(path: string, options: Parameters<typeof $fetch<T>>[1] = {}) {
    return $fetch<T>(`${base}${path}`, {
      credentials: 'include',
      ...options,
    })
  }

  return { request, base }
}
