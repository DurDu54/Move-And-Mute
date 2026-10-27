import { getRequestURL, useRuntimeConfig, useServerHooks } from 'nuxt/server'
import { createSocialPreviewMeta, roomShareLocale, socialLocales } from '../../shared/social-preview'
import tr from '../../i18n/locales/tr.json'
import en from '../../i18n/locales/en.json'
import es from '../../i18n/locales/es.json'

const catalogs = { tr: tr.seo, en: en.seo, es: es.seo }
const escapeHtml = (value: string) => value.replace(/[&<>"']/g, char => ({
  '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;',
}[char]!))

export default defineNitroPlugin(() => {
  // Room gameplay stays client rendered. Link-preview crawlers still receive a
  // complete, locale-aware card without looking up or joining a guest room.
  useServerHooks().hook('render:html', (html, { event }) => {
    const path = getRequestURL(event).pathname
    const locale = roomShareLocale(path)
    if (!locale) return

    const seo = catalogs[locale]
    const config = useRuntimeConfig(event)
    const url = new URL(path, String(config.public.siteUrl)).href
    const meta = [
      { name: 'description', content: seo.roomShareDescription },
      { name: 'robots', content: 'noindex, nofollow, noarchive' },
      ...createSocialPreviewMeta({
        title: seo.roomShareTitle,
        description: seo.roomShareDescription,
        url,
        locale,
        imageAlt: seo.socialImageAlt,
      }),
    ]

    html.htmlAttrs = html.htmlAttrs.map(attrs => attrs.replace(/(?:^|\s)(?:lang|dir)=(?:"[^"]*"|'[^']*')/g, '').trim()).filter(Boolean)
    html.htmlAttrs.push(`lang="${socialLocales[locale].language}" dir="ltr"`)
    html.head.push(`<title>${escapeHtml(seo.roomShareTitle)}</title>`)
    html.head.push(...meta.map(tag => {
      const attribute = 'property' in tag ? `property="${escapeHtml(tag.property!)}"` : `name="${escapeHtml(tag.name!)}"`
      return `<meta ${attribute} content="${escapeHtml(tag.content)}">`
    }))
  })
})
