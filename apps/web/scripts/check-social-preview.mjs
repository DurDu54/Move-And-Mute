import assert from 'node:assert/strict'
import { spawn } from 'node:child_process'
import { once } from 'node:events'
import { readFile } from 'node:fs/promises'
import { createServer } from 'node:net'
import { setTimeout as delay } from 'node:timers/promises'

// Exercise the production HTTP response, not browser-generated metadata. A link
// preview crawler does not run the room's JavaScript or join a guest session.
const socket = createServer()
socket.listen(0, '127.0.0.1')
await once(socket, 'listening')
const port = socket.address().port
await new Promise(resolve => socket.close(resolve))
const localOrigin = `http://127.0.0.1:${port}`
const siteOrigin = 'https://www.moveandmute.com'
const imagePath = '/images/social/move-and-mute-og.jpg'
let serverOutput = ''
const server = spawn(process.execPath, ['.output/server/index.mjs'], {
  cwd: new URL('..', import.meta.url),
  env: {
    ...process.env,
    PORT: String(port),
    HOST: '127.0.0.1',
    NUXT_PUBLIC_SITE_URL: siteOrigin,
    // Preview generation must work with no application API available.
    NUXT_PUBLIC_API_BASE: 'http://127.0.0.1:1',
  },
  stdio: ['ignore', 'pipe', 'pipe'],
})
server.stdout.on('data', chunk => { serverOutput += chunk })
server.stderr.on('data', chunk => { serverOutput += chunk })

const decode = value => value.replace(/&(?:amp|lt|gt|quot|#39);/g, entity => ({
  '&amp;': '&', '&lt;': '<', '&gt;': '>', '&quot;': '"', '&#39;': "'",
}[entity]))

function readHead(html) {
  const head = html.match(/<head>([\s\S]*?)<\/head>/i)?.[1]
  assert.ok(head, 'HTML head must be present')
  const tags = [...head.matchAll(/<meta\b[^>]*>/gi)].map(([tag]) => {
    const attributes = Object.fromEntries([...tag.matchAll(/([\w:-]+)="([^"]*)"/g)].map(([, key, value]) => [key, decode(value)]))
    return attributes
  })
  const all = name => tags.filter(tag => tag.property === name || tag.name === name).map(tag => tag.content)
  const one = name => {
    const values = all(name)
    assert.equal(values.length, 1, `Expected one ${name}, received ${values.length}`)
    assert.ok(values[0], `${name} must not be empty`)
    return values[0]
  }
  return { all, one, head }
}

try {
  for (let attempt = 0; ; attempt++) {
    try {
      await fetch(`${localOrigin}/en`)
      break
    } catch {
      if (server.exitCode !== null || attempt >= 100) throw new Error(`Production server did not start:\n${serverOutput}`)
      await delay(100)
    }
  }

  const locales = {
    tr: { language: 'tr-TR', og: 'tr_TR', room: 'oda', create: 'oda-olustur' },
    en: { language: 'en', og: 'en_US', room: 'room', create: 'create-room' },
    es: { language: 'es', og: 'es_ES', room: 'sala', create: 'crear-sala' },
  }
  let checked = 0
  for (const [locale, paths] of Object.entries(locales)) {
    const catalog = JSON.parse(await readFile(new URL(`../i18n/locales/${locale}.json`, import.meta.url), 'utf8')).seo
    const pages = [
      { path: `/${locale}`, title: catalog.homeTitle, description: catalog.homeDescription },
      { path: `/${locale}/${paths.create}`, title: catalog.createTitle, description: catalog.createDescription },
      { path: `/${paths.room}/SHARE1`, title: catalog.roomShareTitle, description: catalog.roomShareDescription, room: true },
    ]
    for (const page of pages) {
      const query = page.room ? '?nickname=PRIVATE_QUERY&message=PRIVATE_MESSAGE' : ''
      // A contradictory locale cookie must not override the invite URL language.
      const response = await fetch(`${localOrigin}${page.path}${query}`, {
        headers: { 'user-agent': 'WhatsApp/2.24', cookie: 'moveandmute_locale=es' },
      })
      assert.equal(response.status, 200, page.path)
      const html = await response.text()
      const meta = readHead(html)
      assert.equal(meta.one('og:title'), page.title, page.path)
      assert.equal(meta.one('og:description'), page.description, page.path)
      assert.equal(meta.one('og:url'), `${siteOrigin}${page.path}`, page.path)
      assert.equal(meta.one('og:type'), 'website')
      assert.equal(meta.one('og:site_name'), 'Move & Mute')
      assert.equal(meta.one('og:locale'), paths.og)
      assert.equal(meta.all('og:locale:alternate').length, 2)
      assert.equal(meta.one('og:image'), `${siteOrigin}${imagePath}`)
      assert.equal(meta.one('og:image:secure_url'), `${siteOrigin}${imagePath}`)
      assert.equal(meta.one('og:image:type'), 'image/jpeg')
      assert.equal(meta.one('og:image:width'), '1200')
      assert.equal(meta.one('og:image:height'), '630')
      assert.equal(meta.one('og:image:alt'), catalog.socialImageAlt)
      assert.equal(meta.one('twitter:card'), 'summary_large_image')
      assert.equal(meta.one('twitter:title'), page.title)
      assert.equal(meta.one('twitter:description'), page.description)
      assert.equal(meta.one('twitter:image'), `${siteOrigin}${imagePath}`)
      assert.equal(meta.one('twitter:image:alt'), catalog.socialImageAlt)
      assert.match(html.match(/<html\b[^>]*>/i)?.[0] || '', new RegExp(`lang="${paths.language}"`))
      assert.ok(!meta.head.includes('PRIVATE_QUERY') && !meta.head.includes('PRIVATE_MESSAGE'), 'Query data must not enter metadata')
      if (page.room) {
        assert.match(response.headers.get('x-robots-tag') || '', /noindex/)
        assert.match(response.headers.get('cache-control') || '', /private.*no-store/)
        assert.match(meta.one('robots'), /noindex/)
        assert.equal(response.headers.get('set-cookie'), null, 'A preview must not create a guest session')
        assert.ok(!page.title.includes('SHARE1') && !page.description.includes('SHARE1'))
      } else {
        assert.ok(!meta.all('robots').some(value => value.includes('noindex')), 'Public landing pages stay indexable')
      }
      checked++
    }
  }

  const root = await fetch(`${localOrigin}/`, { headers: { 'user-agent': 'WhatsApp/2.24', 'accept-language': 'en' } })
  assert.equal(root.status, 200)
  const rootMeta = readHead(await root.text())
  assert.equal(rootMeta.one('og:url'), `${siteOrigin}/en`, 'Root sharing must resolve to a complete localized home card')

  const encodedPath = '/oda/%22%3E%3Cmeta%20name%3D%22x-injected%22%20content%3D%22bad%22%3E'
  const encodedResponse = await fetch(`${localOrigin}${encodedPath}?name=PRIVATE_QUERY`)
  assert.equal(encodedResponse.status, 200)
  const encodedMeta = readHead(await encodedResponse.text())
  assert.equal(encodedMeta.one('og:url'), `${siteOrigin}${encodedPath}`)
  assert.equal(encodedMeta.all('x-injected').length, 0, 'Encoded room paths must not inject HTML')
  assert.ok(!encodedMeta.head.includes('PRIVATE_QUERY'))

  const image = await fetch(`${localOrigin}${imagePath}`)
  assert.equal(image.status, 200)
  assert.match(image.headers.get('content-type') || '', /image\/jpeg/)
  const bytes = new Uint8Array(await image.arrayBuffer())
  assert.ok(bytes.byteLength < 600_000, 'Keep the social image small enough to fetch quickly')
  assert.deepEqual([...bytes.slice(0, 3)], [0xff, 0xd8, 0xff])
  console.log(`Social preview HTTP checks passed: ${checked} localized home/create/room responses, root redirect, escaped invite path, and shared JPEG.`)
} finally {
  server.kill('SIGTERM')
  if (server.exitCode === null) await once(server, 'exit')
}
