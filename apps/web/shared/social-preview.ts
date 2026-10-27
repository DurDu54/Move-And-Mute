export type SocialLocale = 'tr' | 'en' | 'es'

type SocialPreviewOptions = {
  title: string
  description: string
  url: string
  locale: string
  imageAlt: string
}

export const socialLocales = {
  tr: { language: 'tr-TR', openGraph: 'tr_TR' },
  en: { language: 'en', openGraph: 'en_US' },
  es: { language: 'es', openGraph: 'es_ES' },
} as const

/** The same card fields are used by Vue pages and the room's initial HTML. */
export function createSocialPreviewMeta(options: SocialPreviewOptions) {
  const locale = Object.hasOwn(socialLocales, options.locale) ? options.locale as SocialLocale : 'en'
  const imageUrl = new URL('/images/social/move-and-mute-og.jpg', options.url).href
  return [
    { property: 'og:type', content: 'website' },
    { property: 'og:site_name', content: 'Move & Mute' },
    { property: 'og:title', content: options.title },
    { property: 'og:description', content: options.description },
    { property: 'og:url', content: options.url },
    { property: 'og:image', content: imageUrl },
    ...(imageUrl.startsWith('https:') ? [{ property: 'og:image:secure_url', content: imageUrl }] : []),
    { property: 'og:image:type', content: 'image/jpeg' },
    { property: 'og:image:width', content: '1200' },
    { property: 'og:image:height', content: '630' },
    { property: 'og:image:alt', content: options.imageAlt },
    { property: 'og:locale', content: socialLocales[locale].openGraph },
    ...Object.entries(socialLocales)
      .filter(([code]) => code !== locale)
      .map(([, value]) => ({ property: 'og:locale:alternate', content: value.openGraph })),
    { name: 'twitter:card', content: 'summary_large_image' },
    { name: 'twitter:title', content: options.title },
    { name: 'twitter:description', content: options.description },
    { name: 'twitter:image', content: imageUrl },
    { name: 'twitter:image:alt', content: options.imageAlt },
  ]
}

/** Match only actual invite routes, never a locale-prefixed public page. */
export function roomShareLocale(path: string): SocialLocale | undefined {
  const match = /^\/(room|oda|sala)\/[^/]+\/?$/.exec(path)
  if (!match) return
  return match[1] === 'oda' ? 'tr' : match[1] === 'sala' ? 'es' : 'en'
}
