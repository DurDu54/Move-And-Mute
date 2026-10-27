export default defineEventHandler((event) => {
  const config = useRuntimeConfig(event)
  const enabled = config.public.googleAnalyticsEnabled === true
    || String(config.public.googleAnalyticsEnabled) === 'true'
  const measurementId = String(config.public.googleAnalyticsId || '')

  // This must bypass static-page and intermediary caches. It exposes only
  // public frontend settings and does not read or create a guest session.
  setResponseHeader(event, 'Cache-Control', 'private, no-store')
  setResponseHeader(event, 'X-Robots-Tag', 'noindex, nofollow')
  return {
    enabled: enabled && /^G-[A-Z0-9]+$/i.test(measurementId),
    measurementId,
  }
})
