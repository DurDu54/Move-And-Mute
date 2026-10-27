import { createSocialPreviewMeta } from '~~/shared/social-preview'

type PublicSeoOptions = {
  title: () => string
  description: () => string
  indexable?: boolean
}

/** Shared head tags and structured data for locale-prefixed, public pages. */
export function usePublicSeo(options: PublicSeoOptions) {
  const { locale, t } = useI18n()
  const route = useRoute()
  const localizedHead = useLocaleHead({ lang: true, dir: true, seo: true })
  const localizedLinks = computed(() => localizedHead.value.link.filter(link =>
    !(link.rel === 'alternate' && link.hreflang === 'tr-TR'),
  ))
  const localizedMeta = computed(() => localizedHead.value.meta.filter(meta =>
    meta.property !== 'og:locale' && meta.property !== 'og:locale:alternate',
  ))

  const canonicalUrl = computed(() => {
    const canonical = localizedLinks.value.find(link => link.rel === 'canonical')
    if (canonical?.href) return String(canonical.href)
    return `https://www.moveandmute.com${route.path}`
  })

  const structuredData = computed(() => {
    const url = canonicalUrl.value
    const origin = url.startsWith('http') ? new URL(url).origin : 'https://www.moveandmute.com'
    const websiteId = `${origin}/#website`
    const website = {
      '@context': 'https://schema.org',
      '@type': 'WebSite',
      '@id': websiteId,
      name: 'Move & Mute',
      url: origin,
      inLanguage: locale.value,
    }
    const page = {
      '@context': 'https://schema.org',
      // Google retired HowTo rich results, so instructional content stays a
      // regular WebPage instead of advertising an unsupported enhancement.
      '@type': 'WebPage',
      '@id': `${url}#page`,
      name: options.title(),
      description: options.description(),
      url,
      inLanguage: locale.value,
      isPartOf: { '@id': websiteId },
    }
    return [website, page]
  })

  useSeoMeta({
    title: options.title,
    description: options.description,
    ...(options.indexable === false ? { robots: 'noindex, nofollow, noarchive' } : {}),
  })

  useHead(() => ({
    htmlAttrs: localizedHead.value.htmlAttrs,
    link: localizedLinks.value,
    meta: [
      ...localizedMeta.value.filter(meta => meta.property !== 'og:url'),
      ...createSocialPreviewMeta({
        title: options.title(),
        description: options.description(),
        url: canonicalUrl.value,
        locale: locale.value,
        imageAlt: t('seo.socialImageAlt'),
      }),
    ],
    script: [{
      key: 'public-structured-data',
      type: 'application/ld+json',
      innerHTML: JSON.stringify(structuredData.value),
    }],
  }))
}
