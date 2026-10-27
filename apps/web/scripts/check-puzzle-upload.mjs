// Local API integration regression. Creates disposable private guest rooms that
// expire through the normal room lifecycle; does not touch existing rooms.
import assert from 'node:assert/strict'
import { readFile } from 'node:fs/promises'

const base = process.env.UPLOAD_QA_API_BASE || 'http://127.0.0.1:5228'
assert.ok(['127.0.0.1', 'localhost', '[::1]'].includes(new URL(base).hostname), 'Use a local test API only.')
const webp = Buffer.from('UklGRi4AAABXRUJQVlA4ICIAAABwAQCdASoQABAAAUAmJYgCdAF1AAD+8GxmB/jf6tfJkOAA', 'base64')
const jpeg = await readFile(new URL('../public/images/puzzles/garden-hd.jpg', import.meta.url))
const png = await readFile(new URL('../public/images/puzzles/coast.png', import.meta.url))
let checks = 0
const session = () => ({ cookie: '' })

async function call(user, path, { method = 'GET', json, bytes, type } = {}) {
  const headers = {}
  if (user.cookie) headers.Cookie = user.cookie
  if (json !== undefined) headers['Content-Type'] = 'application/json'
  if (type) headers['Content-Type'] = type
  const response = await fetch(base + path, {
    method, headers, body: json === undefined ? bytes : JSON.stringify(json), signal: AbortSignal.timeout(20000),
  })
  const cookie = response.headers.get('set-cookie')
  if (cookie) user.cookie = cookie.split(';')[0]
  return response
}

async function expectStatus(response, expected, description) {
  assert.equal(response.status, expected, `${description}: ${await response.clone().text()}`)
  checks++
  return response
}

async function create(user) {
  const response = await call(user, '/api/rooms', { method: 'POST', json: {
    name: `Upload regression ${Date.now()}`, capacity: 4, visibility: 'Private', geometry: 'ClassicJigsaw',
    pieceCount: 48, showPlacementGuides: true, imagePreset: 'forest', ownerDisplayName: 'Upload QA',
  } })
  await expectStatus(response, 201, 'Create private room')
  return (await response.json()).room.code
}

const owner = session(), guest = session()
const code = await create(owner)
const room = `/api/rooms/${code}`
await expectStatus(await call(guest, `${room}/join`, { method: 'POST', json: { displayName: 'Upload Guest QA' } }), 200, 'Independent guest joins')
const upload = (user, bytes, type) => call(user, `${room}/images`, { method: 'POST', bytes, type })
const configure = (user, imagePreset) => call(user, `${room}/puzzle/settings`, { method: 'PUT', json: {
  geometry: 'ClassicJigsaw', pieceCount: 48, showPlacementGuides: false, imagePreset,
} })

let lastImage
for (const [type, bytes] of [['image/jpeg', jpeg], ['image/png', png], ['image/webp', webp]]) {
  const response = await expectStatus(await upload(owner, bytes, type), 200, `Upload ${type}`)
  const { imagePreset } = await response.json()
  const downloaded = await expectStatus(await call(guest, `${room}/images/${imagePreset}`), 200, `Guest reads ${type}`)
  assert.equal(downloaded.headers.get('content-type'), type)
  assert.deepEqual(Buffer.from(await downloaded.arrayBuffer()), bytes, `${type} bytes are durable and unchanged`)
  checks++
  const applied = await expectStatus(await configure(owner, imagePreset), 200, `Apply ${type}`)
  assert.equal((await applied.json()).room.imagePreset, imagePreset)
  const guestView = await (await call(guest, room)).json()
  assert.equal(guestView.imagePreset, imagePreset, 'Guest sees the authoritative custom image')
  checks++
  lastImage = imagePreset
}

await expectStatus(await upload(session(), jpeg, 'image/jpeg'), 401, 'Missing guest cookie is rejected')
await expectStatus(await upload(guest, jpeg, 'image/jpeg'), 400, 'Non-owner upload is rejected')
await expectStatus(await configure(guest, lastImage), 400, 'Non-owner puzzle replacement is rejected')
await expectStatus(await upload(owner, Buffer.alloc(0), 'image/png'), 400, 'Empty image is rejected')
await expectStatus(await upload(owner, png.subarray(0, 8), 'image/png'), 400, 'Truncated PNG is rejected')
await expectStatus(await upload(owner, jpeg.subarray(0, 20), 'image/jpeg'), 400, 'Truncated JPEG is rejected')
await expectStatus(await upload(owner, webp.subarray(0, 20), 'image/webp'), 400, 'Truncated WebP is rejected')
await expectStatus(await upload(owner, png, 'image/jpeg'), 400, 'MIME mismatch is rejected')
await expectStatus(await upload(owner, Buffer.from('<svg/>'), 'image/svg+xml'), 400, 'Unsupported type is rejected')
await expectStatus(await upload(owner, Buffer.alloc(10 * 1024 * 1024 + 1), 'image/png'), 413, 'Oversized image is rejected')
await expectStatus(await configure(owner, 'upload-00000000000000000000000000000000-png'), 400, 'Missing asset is rejected')
const otherRoom = await create(guest)
await expectStatus(await call(guest, `/api/rooms/${otherRoom}/puzzle/settings`, { method: 'PUT', json: {
  geometry: 'ClassicJigsaw', pieceCount: 48, showPlacementGuides: true, imagePreset: lastImage,
} }), 400, 'Another room cannot reference this asset')
await expectStatus(await call(guest, `/api/rooms/${otherRoom}/puzzle/settings`, { method: 'PUT', json: {
  geometry: 'ClassicJigsaw', pieceCount: 48, showPlacementGuides: true, imagePreset: ` ${lastImage} `,
} }), 400, 'Whitespace does not bypass the asset room check')
await expectStatus(await call(owner, `${room}/resume`, { method: 'POST' }), 200, 'Owner resumes same guest room')
assert.equal((await (await call(owner, room)).json()).imagePreset, lastImage, 'Rejected operations preserve the accepted image')
checks++
console.log(`PASS: ${checks} upload checks. Disposable private rooms: ${code}, ${otherRoom}.`)
