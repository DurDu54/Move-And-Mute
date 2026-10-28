export default defineNuxtConfig({
  compatibilityDate: '2026-10-27',
  runtimeConfig: {
    public: {
      siteUrl: process.env.NUXT_PUBLIC_SITE_URL || 'https://www.moveandmute.com',
      apiBase: process.env.NUXT_PUBLIC_API_BASE || 'http://127.0.0.1:5228',
      // Production is opt-in enabled by default; local dev stays disabled.
      // The browser reads the current server setting instead of a prerendered
      // copy, so NUXT_PUBLIC_GOOGLE_ANALYTICS_ENABLED=false remains effective.
      googleAnalyticsEnabled: process.env.NODE_ENV === 'production',
      googleAnalyticsId: 'G-LF1Z8C7SLC',
    },
  },
  devtools: { enabled: false },
  app: {
    head: {
      viewport: 'width=device-width, initial-scale=1, interactive-widget=resizes-content',
      // Keep the browser's automatic safe-area insets for both web and installed
      // windows. Edge-to-edge cover would also require auditing room overlays.
      meta: [
        { name: 'theme-color', content: '#416652' },
        { name: 'application-name', content: 'Move & Mute' },
        { name: 'mobile-web-app-capable', content: 'yes' },
        { name: 'apple-mobile-web-app-capable', content: 'yes' },
        { name: 'apple-mobile-web-app-title', content: 'Move & Mute' },
        { name: 'apple-mobile-web-app-status-bar-style', content: 'default' },
      ],
      link: [
        { rel: 'icon', href: '/favicon.ico', sizes: '16x16 32x32 48x48' },
        { rel: 'icon', href: '/favicon.svg', type: 'image/svg+xml', sizes: 'any' },
        { rel: 'apple-touch-icon', href: '/apple-touch-icon.png', sizes: '180x180' },
      ],
    },
  },
  css: ['~/assets/css/main.css'],
  modules: ['@nuxtjs/i18n'],
  routeRules: {
    // Locale-prefixed public pages are stable SEO pages. The unprefixed root
    // must stay request-aware so browser language detection can choose a locale.
    '/tr': { prerender: true },
    '/en': { prerender: true },
    '/es': { prerender: true },
    '/tr/**': { prerender: true },
    '/en/**': { prerender: true },
    '/es/**': { prerender: true },
    '/room/**': { ssr: false, headers: { 'X-Robots-Tag': 'noindex, nofollow, noarchive', 'Cache-Control': 'private, no-store' } },
    '/oda/**': { ssr: false, headers: { 'X-Robots-Tag': 'noindex, nofollow, noarchive', 'Cache-Control': 'private, no-store' } },
    '/sala/**': { ssr: false, headers: { 'X-Robots-Tag': 'noindex, nofollow, noarchive', 'Cache-Control': 'private, no-store' } },
    '/tr/join': { headers: { 'X-Robots-Tag': 'noindex, nofollow, noarchive', 'Cache-Control': 'private, no-store' } },
    '/en/join': { headers: { 'X-Robots-Tag': 'noindex, nofollow, noarchive', 'Cache-Control': 'private, no-store' } },
    '/es/join': { headers: { 'X-Robots-Tag': 'noindex, nofollow, noarchive', 'Cache-Control': 'private, no-store' } },
  },
  i18n: {
    strategy: 'prefix',
    defaultLocale: 'en',
    baseUrl: process.env.NUXT_PUBLIC_SITE_URL || 'https://www.moveandmute.com',
    locales: [
      { code: 'tr', language: 'tr-TR', name: 'Türkçe', file: 'tr.json' },
      { code: 'en', language: 'en', name: 'English', file: 'en.json' },
      { code: 'es', language: 'es', name: 'Español', file: 'es.json' },
    ],
    langDir: 'locales',
    detectBrowserLanguage: {
      useCookie: true,
      cookieKey: 'moveandmute_locale',
      fallbackLocale: 'en',
      redirectOn: 'root',
      alwaysRedirect: false,
    },
  },
})
