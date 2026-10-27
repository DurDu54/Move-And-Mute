export default defineNuxtConfig({
  compatibilityDate: '2026-10-27',
  runtimeConfig: {
    public: {
      apiBase: process.env.NUXT_PUBLIC_API_BASE || 'http://127.0.0.1:5228',
    },
  },
  devtools: { enabled: false },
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
    '/room/**': { ssr: false },
    '/oda/**': { ssr: false },
    '/sala/**': { ssr: false },
  },
  i18n: {
    strategy: 'prefix',
    defaultLocale: 'en',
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
