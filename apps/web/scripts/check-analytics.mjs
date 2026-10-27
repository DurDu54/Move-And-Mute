import assert from 'node:assert/strict'
import { spawn } from 'node:child_process'
import { once } from 'node:events'
import { readFile } from 'node:fs/promises'
import { stripTypeScriptTypes } from 'node:module'
import { createServer } from 'node:net'
import { setTimeout as delay } from 'node:timers/promises'
import vm from 'node:vm'
import { computed, effectScope, nextTick, ref, watch } from 'vue'

const webRoot = new URL('..', import.meta.url)
const flush = async () => { await nextTick(); await new Promise(setImmediate) }

async function checkRuntimeEnvironment(overrides, expectedEnabled, expectedId = 'G-LF1Z8C7SLC') {
  const socket = createServer()
  socket.listen(0, '127.0.0.1')
  await once(socket, 'listening')
  const port = socket.address().port
  await new Promise(resolve => socket.close(resolve))
  const environment = { ...process.env, HOST: '127.0.0.1', PORT: String(port) }
  delete environment.NUXT_PUBLIC_GOOGLE_ANALYTICS_ENABLED
  delete environment.NUXT_PUBLIC_GOOGLE_ANALYTICS_ID
  Object.assign(environment, overrides)
  const server = spawn(process.execPath, ['.output/server/index.mjs'], {
    cwd: webRoot, env: environment, stdio: ['ignore', 'pipe', 'pipe'],
  })
  let output = ''
  server.stdout.on('data', chunk => { output += chunk })
  server.stderr.on('data', chunk => { output += chunk })
  const origin = 'http://127.0.0.1:' + port
  try {
    let response
    for (let attempt = 0; ; attempt++) {
      try {
        response = await fetch(origin + '/analytics-config', {
          headers: { cookie: 'moveandmute_guest=PRIVATE_GUEST_TOKEN' },
        })
        break
      } catch {
        if (server.exitCode !== null || attempt >= 100) throw new Error('Server did not start: ' + output)
        await delay(100)
      }
    }
    assert.equal(response.status, 200)
    assert.match(response.headers.get('cache-control') || '', /private.*no-store/)
    assert.match(response.headers.get('x-robots-tag') || '', /noindex/)
    assert.equal(response.headers.get('set-cookie'), null)
    const data = await response.json()
    assert.deepEqual(Object.keys(data).sort(), ['enabled', 'measurementId'])
    assert.equal(data.enabled, expectedEnabled)
    assert.equal(data.measurementId, expectedId)
    assert.ok(!JSON.stringify(data).includes('PRIVATE_GUEST_TOKEN'))

    // This page can contain a baked build-time flag. The frontend must use
    // /analytics-config instead, including when the runtime flag is opposite.
    const page = await fetch(origin + '/en')
    assert.equal(page.status, 200)
    assert.match(await page.text(), /googleAnalyticsEnabled:/)
  } finally {
    server.kill('SIGTERM')
    if (server.exitCode === null) await once(server, 'exit')
  }
}

await checkRuntimeEnvironment({}, true)
await checkRuntimeEnvironment({ NUXT_PUBLIC_GOOGLE_ANALYTICS_ENABLED: 'false' }, false)
await checkRuntimeEnvironment({ NUXT_PUBLIC_GOOGLE_ANALYTICS_ENABLED: 'true', NUXT_PUBLIC_GOOGLE_ANALYTICS_ID: 'G-CHECKLOCAL1' }, true, 'G-CHECKLOCAL1')
await checkRuntimeEnvironment({ NUXT_PUBLIC_GOOGLE_ANALYTICS_ENABLED: 'true', NUXT_PUBLIC_GOOGLE_ANALYTICS_ID: 'invalid' }, false, 'invalid')

const composableSource = stripTypeScriptTypes(
  (await readFile(new URL('../app/composables/useAnalyticsConsent.ts', import.meta.url), 'utf8'))
    .replaceAll('import.meta.client', 'true')
    .replace('export function', 'function'),
)

for (const [result, expected] of [
  [{ enabled: true, measurementId: 'G-CHECKLOCAL1' }, true],
  [{ enabled: false, measurementId: 'G-CHECKLOCAL1' }, false],
  [{ enabled: true, measurementId: 'invalid' }, false],
  [new Error('Unavailable'), false],
]) {
  const states = new Map()
  let request
  const context = vm.createContext({
    computed,
    useState: (key, create) => {
      if (!states.has(key)) states.set(key, ref(create()))
      return states.get(key)
    },
    $fetch: async (url, options) => {
      request = { url, options }
      if (result instanceof Error) throw result
      return result
    },
    localStorage: { getItem: () => null },
  })
  vm.runInContext(composableSource, context)
  const analytics = context.useAnalyticsConsent()
  assert.equal(analytics.enabled.value, false, 'No analytics before runtime settings resolve')
  await analytics.loadRuntimeSettings()
  assert.equal(analytics.enabled.value, expected)
  assert.equal(analytics.choice.value, 'unknown', 'Fetching settings is not consent')
  assert.equal(request.url, '/analytics-config')
  assert.equal(request.options.credentials, 'omit')
  assert.equal(request.options.cache, 'no-store')
  assert.equal(request.options.retry, 0)
}

const pluginSource = stripTypeScriptTypes(
  (await readFile(new URL('../app/plugins/gtag.client.ts', import.meta.url), 'utf8'))
    .replace(/^import .* from 'vue-gtag'\r?\n/m, '')
    .replace('export default defineNuxtPlugin', 'globalThis.plugin = defineNuxtPlugin'),
)

function createHarness({ initialChoice = 'unknown', initialEnabled = false, delayedLoader = false } = {}) {
  const enabled = ref(initialEnabled)
  const choice = ref(initialChoice)
  const measurementId = ref('G-CHECKLOCAL1')
  const currentRoute = ref({ path: '/tr', fullPath: '/tr?private=SECRET' })
  const calls = { scripts: 0, events: [], config: [], consent: [], optIn: 0, optOut: 0, cookieDeletes: [], runtimeLoads: 0 }
  let resolveLoader
  const document = {
    title: 'Public test page',
    referrer: 'https://example.test/PRIVATE_REFERRER?secret=SECRET',
    get cookie() { return '_ga=test; _ga_CHECK=test; guest=keep' },
    set cookie(value) { calls.cookieDeletes.push(value) },
  }
  const hooks = {}
  const context = vm.createContext({
    URL, document,
    window: { location: { origin: 'https://www.moveandmute.test', protocol: 'https:', hostname: 'www.moveandmute.test' } },
    defineNuxtPlugin: plugin => plugin,
    useAnalyticsConsent: () => ({
      enabled, choice, measurementId,
      loadSavedChoice: () => {},
      loadRuntimeSettings: async () => { calls.runtimeLoads++ },
    }),
    watch,
    configure: options => { calls.config.push(options) },
    updateGtagConfig: options => { calls.config.push(options) },
    addGtag: () => {
      calls.scripts++
      return delayedLoader ? new Promise(resolve => { resolveLoader = resolve }) : Promise.resolve()
    },
    consent: (command, value) => { calls.consent.push({ command, value }) },
    event: (name, value) => { calls.events.push({ name, value }) },
    optIn: () => { calls.optIn++ },
    optOut: () => { calls.optOut++ },
  })
  vm.runInContext(pluginSource, context)
  const scope = effectScope()
  scope.run(() => context.plugin({
    $router: {
      currentRoute,
      beforeEach: callback => { hooks.before = callback },
      afterEach: callback => { hooks.after = callback },
    },
  }))
  return {
    enabled, choice, calls, stop: () => scope.stop(),
    resolveLoader: () => resolveLoader?.(),
    navigate: async (path, failure) => {
      const from = currentRoute.value
      const to = { path, fullPath: path + '?private=SECRET' }
      await hooks.before(to)
      currentRoute.value = to
      await hooks.after(to, from, failure)
      await flush()
    },
  }
}

// Even saved permission cannot bypass a disabled/unresolved production flag.
const disabled = createHarness({ initialChoice: 'granted' })
await flush()
assert.equal(disabled.calls.scripts, 0)
assert.equal(disabled.calls.events.length, 0)
assert.equal(disabled.calls.runtimeLoads, 1)
disabled.stop()

const normal = createHarness()
normal.enabled.value = true
await flush()
assert.equal(normal.calls.scripts, 0)
normal.choice.value = 'denied'
await flush()
assert.equal(normal.calls.scripts, 0)
normal.choice.value = 'granted'
await flush()
assert.equal(normal.calls.scripts, 1)
assert.equal(normal.calls.events.length, 1)
assert.equal(normal.calls.config[0].initMode, 'manual')
assert.equal(normal.calls.config[0].consentMode, 'denied')
assert.equal(normal.calls.config[0].config.send_page_view, false)
assert.equal(normal.calls.config[0].config.allow_google_signals, false)
await normal.navigate('/tr')
assert.equal(normal.calls.events.length, 1, 'Do not duplicate the same route')
for (const segment of ['room', 'oda', 'sala']) {
  await normal.navigate('/' + segment + '/PRIVATE_ROOM_CODE')
  const event = normal.calls.events.at(-1)
  assert.equal(event.value.page_path, '/' + segment + '/:roomCode')
  assert.equal(event.value.page_title, 'Move & Mute Room')
}
assert.ok(!JSON.stringify(normal.calls.events).includes('PRIVATE_ROOM_CODE'))
assert.ok(!JSON.stringify(normal.calls.events).includes('SECRET'))
assert.ok(!JSON.stringify(normal.calls.events).includes('PRIVATE_REFERRER'))
assert.ok(!JSON.stringify(normal.calls.config).includes('PRIVATE_ROOM_CODE'))
assert.ok(!JSON.stringify(normal.calls.config).includes('SECRET'))
normal.choice.value = 'denied'
await flush()
const previousCount = normal.calls.events.length
await normal.navigate('/en')
assert.equal(normal.calls.events.length, previousCount)
assert.ok(normal.calls.cookieDeletes.some(cookie => cookie.includes('domain=moveandmute.test')))
assert.ok(!normal.calls.cookieDeletes.some(cookie => cookie.startsWith('guest=')))
normal.choice.value = 'granted'
await flush()
assert.equal(normal.calls.scripts, 1, 'Reusing permission must not inject another Google script')
normal.stop()

// Withdrawal during the external download must not be overwritten by its completion.
const pending = createHarness({ initialEnabled: true, initialChoice: 'granted', delayedLoader: true })
await flush()
assert.equal(pending.calls.scripts, 1)
pending.choice.value = 'denied'
await flush()
pending.resolveLoader()
await flush()
assert.equal(pending.calls.events.length, 0)
assert.equal(pending.calls.optIn, 0)
assert.ok(!pending.calls.consent.some(call => call.value.analytics_storage === 'granted'))
pending.choice.value = 'granted'
await flush()
assert.equal(pending.calls.events.length, 1)
assert.equal(pending.calls.scripts, 1)
pending.enabled.value = false
await flush()
await pending.navigate('/es')
assert.equal(pending.calls.events.length, 1, 'Disabling the feature must stop measurement')
pending.stop()

console.log('Analytics checks passed: production defaults/overrides, uncached settings, consent gating, redacted room routes, withdrawal race, and single script initialization. No Google requests were sent.')
