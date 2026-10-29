// Deterministic renderer regression using the installed Konva scene graph.
// Canvas pixels are stubbed: this counts invalidations/resources and exercises
// pointer state, not GPU time, browser hit-testing, frame rate or device usability.
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { stripTypeScriptTypes } from 'node:module'
import vm from 'node:vm'
import Konva from 'konva'
import { generatePuzzlePieces } from '@svgsketch/core'

let frames = [], pathCount = 0, sourceDraws = 0
const canvas = () => {
  const element = { style: {}, width: 0, height: 0 }
  const context = new Proxy({ canvas: element, measureText: () => ({ width: 20 }),
    getTransform: () => ({ a: 1, b: 0, c: 0, d: 1, e: 0, f: 0 }),
    getImageData: () => ({ data: new Uint8ClampedArray(4) }),
    drawImage: image => { if (image?.sourceImage) sourceDraws++ },
  }, { get: (target, key) => key in target ? target[key] : () => {} })
  element.getContext = () => context
  return element
}
Konva.Util.createCanvasElement = canvas
Konva.Util.requestAnimFrame = callback => frames.push(callback)
const flush = () => { let count = 0; while (frames.length) { assert.ok(count++ < 20); const queue = frames; frames = []; queue.forEach(callback => callback()) } }
const filename = 'apps/web/app/components/PuzzleBoardCanvas.client.vue'
const baseline = process.argv.includes('--baseline')
const sfc = baseline ? execFileSync('git', ['show', `HEAD:${filename}`], { encoding: 'utf8' }) : readFileSync(new URL('../app/components/PuzzleBoardCanvas.client.vue', import.meta.url), 'utf8')
const script = sfc.match(/<script setup lang="ts">([\s\S]*?)<\/script>/)[1]
  .replace(/^import .*$/gm, '').replaceAll('import.meta.client', 'true')
const pieces = Array.from({ length: 384 }, (_, i) => {
  const x = (i % 24) * 27.5, y = Math.floor(i / 24) * 27.5
  return { pieceIndex: i, imageSlot: i, originX: x + 13.75, originY: y + 13.75,
    path: `M ${x} ${y} L ${x + 27.5} ${y} L ${x + 27.5} ${y + 27.5} L ${x} ${y + 27.5} Z`,
    x: x + 360, y: y + 120, isOnBoard: false, isPlaced: false }
})
const props = { snapshot: { geometry: 'Quadrilaterals', geometrySeed: 1, boardX: 360, boardY: 120, boardWidth: 660, boardHeight: 440, pieceCount: 384, pieces, stateVersion: 1 },
  guides: true, zoom: 100, trayOpen: false, remoteDrags: {},
  beginDrag: async () => 'operation', updateDrag: () => {},
  endDrag: async (id, op, x, y, isOnBoard) => { Object.assign(pieces[id], { x, y, isOnBoard }); props.snapshot.stateVersion++ },
}
const environment = {
  Konva, generatePuzzlePieces, defineProps: () => props, defineEmits: () => () => {},
  ref: value => ({ value }), shallowRef: value => ({ value }), onMounted: () => {}, onBeforeUnmount: () => {}, watch: () => {},
  window: { innerHeight: 844, devicePixelRatio: 3 }, document: { createElement: canvas },
  Image: class { naturalWidth = 4096; naturalHeight = 2048; async decode() {} },
  Path2D: class { constructor() { pathCount++ } }, performance,
}
const api = vm.compileFunction(stripTypeScriptTypes('function harness() {\n' + script + `
function setup() {
  host.value = { clientWidth: 390, clientHeight: 600 }
  stage = new Konva.Stage({ width: 390, height: 360 })
  boardLayer = new Konva.Layer({ listening: false }); boardGroup = new Konva.Group()
  pieceLayer = new Konva.Layer(); dragLayer = new Konva.Layer(); trayLayer = new Konva.Layer()
  boardLayer.add(boardGroup); stage.add(boardLayer, pieceLayer, trayLayer, dragLayer)
  scenePieceImage = Object.assign(document.createElement('canvas'), { width: 660, height: 440, sourceImage: true })
  resize()
}
return ({ setup, draw, resize, applyRemoteDrags, onPointerDown, onPointerMove, onPointerUp,
  layers: () => ({ stage, boardLayer, boardGroup, pieceLayer, trayLayer, dragLayer }),
  pointer: (x, y) => stage.setPointersPositions({ clientX: x, clientY: y, pointerId: 1 }),
  active: () => activeDrag, loadScene,
  heartbeat: typeof keepDragAlive === 'function' ? keepDragAlive : undefined,
  imageSize: () => [scenePieceImage.width, scenePieceImage.height],
  viewport: width => { host.value.clientWidth = width; resize() },
})
}` ).replace(/^function harness\(\) \{/, '').replace(/\}\s*$/, ''), Object.keys(environment))(...Object.values(environment))
api.setup(); flush()
const layers = api.layers()
let counts = {}
for (const [name, layer] of Object.entries(layers)) if (layer instanceof Konva.Layer) layer.on('draw', () => counts[name] = (counts[name] ?? 0) + 1)
const resetCounts = () => { counts = {}; pathCount = 0; sourceDraws = 0 }
const event = (node, type = 'pointermove', pointerType = 'touch') => ({ target: node, evt: { pointerId: 1, pointerType, type, target: { setPointerCapture() {} } } })
let node = layers.pieceLayer.findOne('.piece-0')
const pos = node.getAbsolutePosition(); api.pointer(pos.x, pos.y)
api.onPointerDown(event(node, 'pointerdown')); await Promise.resolve(); flush()
resetCounts()
for (let i = 0; i < 120; i++) { api.pointer(80 + i, 150 + i / 4); api.onPointerMove(event(node)); flush() }
console.log(`${baseline ? 'BASELINE' : 'CURRENT'}: 384 pieces, 120 local movement frames`, { draws: counts, paths: pathCount, sourceDraws })
if (!baseline) {
  assert.equal(counts.boardLayer ?? 0, 0, 'Static guides/board must not repaint during local drag')
  assert.equal(counts.pieceLayer ?? 0, 0, 'Stationary pieces must not repaint during local drag')
  assert.equal(counts.trayLayer ?? 0, 0, 'Tray must not repaint during local drag')
  assert.equal(pathCount, 0); assert.equal(sourceDraws, 0, 'Movement must use cached piece bitmap')
}
await api.onPointerUp(event(node, 'pointerup')); flush()
const untouched = layers.pieceLayer.findOne('.piece-2'), background = layers.boardGroup.getChildren()[0]
props.remoteDrags = { 1: { x: 500, y: 300, sequence: 1 } }; api.applyRemoteDrags(); flush(); resetCounts()
for (let i = 0; i < 120; i++) { props.remoteDrags = { 1: { x: 500 + i, y: 300, sequence: i + 2 } }; api.applyRemoteDrags(); flush() }
console.log(`${baseline ? 'BASELINE' : 'CURRENT'}: 120 remote movement frames`, { draws: counts, paths: pathCount, sourceDraws })
if (!baseline) { assert.equal(counts.boardLayer ?? 0, 0); assert.equal(counts.pieceLayer ?? 0, 0); assert.equal(sourceDraws, 0) }
props.remoteDrags = {}; api.applyRemoteDrags(); api.draw(); flush()
if (!baseline) {
  assert.equal(layers.pieceLayer.findOne('.piece-2'), untouched, 'Unchanged nodes survive another player drop')
  assert.equal(layers.boardGroup.getChildren()[0], background, 'Board survives accepted state updates')
  assert.equal(layers.dragLayer.getChildren().length, 0, 'No ghost remote nodes after cancellation')
}
if (baseline) process.exit(0)

// Narrow-screen tray hit rectangles must be disjoint, including arrow controls.
props.trayOpen = true
let icons
for (const width of [280, 320, 360, 390, 768]) {
  api.viewport(width); flush()
  icons = layers.trayLayer.getChildren().filter(item => item.getAttr('inTray'))
  const columns = Math.max(2, Math.min(5, Math.floor((width - 104) / 56)))
  assert.equal(icons.length, columns * 2)
  for (const icon of icons) {
    assert.ok(icon.x() >= 46 && icon.x() + icon.width() <= width - 46, 'Pieces cannot cover arrow controls')
    assert.ok(icon.y() + icon.height() <= layers.stage.height(), 'Pieces must fit in tray')
  }
  for (let i = 0; i < icons.length; i++) for (let j = i + 1; j < icons.length; j++) {
    const a = icons[i], b = icons[j]
    assert.ok(a.x() + a.width() <= b.x() || b.x() + b.width() <= a.x() || a.y() + a.height() <= b.y() || b.y() + b.height() <= a.y(), 'Tray targets cannot overlap')
  }
}
api.viewport(390); flush()
icons = layers.trayLayer.getChildren().filter(item => item.getAttr('inTray'))
// Two participants dragging concurrently: snapshots must preserve the local node.
node = icons[0]; const trayId = node.getAttr('pieceIndex')
const trayPos = node.getAbsolutePosition(); api.pointer(trayPos.x + 26, trayPos.y + 26)
api.onPointerDown(event(node, 'pointerdown')); await Promise.resolve(); flush()
const held = api.active().node
const heldWorld = { ...api.active().latest }
let heartbeatUpdates = 0
props.updateDrag = () => heartbeatUpdates++
api.active().lastUpdateAt -= 3000; api.heartbeat(); flush()
assert.equal(heartbeatUpdates, 1, 'Stationary hold renews server lease')
api.viewport(320); flush(); api.onPointerMove(event(held)); flush()
assert.ok(Math.abs(api.active().latest.x - heldWorld.x) < 1e-8)
assert.ok(Math.abs(api.active().latest.y - heldWorld.y) < 1e-8, 'Viewport changes preserve held world coordinates')
api.viewport(390); flush()
props.snapshot.stateVersion++; api.draw(); flush()
assert.equal(api.active().node, held); assert.equal(layers.stage.find(`.piece-${trayId}`).filter(n => n.isVisible()).length, 1)
api.pointer(200, 160); await api.onPointerUp(event(held, 'pointerup')); flush()
assert.equal(api.active(), undefined)
assert.equal(layers.dragLayer.getChildren().length, 0)
assert.equal(layers.pieceLayer.listening(), true)

// A slow begin followed by release cannot race a second local drag.
let acceptBegin, acceptDrop
props.beginDrag = () => new Promise(resolve => acceptBegin = resolve)
props.endDrag = () => new Promise(resolve => acceptDrop = resolve)
node = layers.pieceLayer.findOne(`.piece-${trayId}`)
api.pointer(node.getAbsolutePosition().x, node.getAbsolutePosition().y)
api.onPointerDown(event(node, 'pointerdown')); flush()
const release = api.onPointerUp(event(node, 'pointerup'))
api.onPointerDown(event(node, 'pointerdown'))
assert.equal(api.active(), undefined, 'Do not start another drag while awaiting accepted drop')
acceptBegin('slow-operation'); await Promise.resolve(); await Promise.resolve()
acceptDrop({}); await release; flush()

// Rejected begin restores both input and the authoritative piece position.
props.beginDrag = async () => { throw Error('locked') }
api.pointer(node.getAbsolutePosition().x, node.getAbsolutePosition().y)
api.onPointerDown(event(node, 'pointerdown')); await Promise.resolve(); await Promise.resolve(); flush()
assert.equal(api.active(), undefined); assert.equal(layers.pieceLayer.listening(), true)
assert.equal(layers.dragLayer.getChildren().length, 0)

// Native touch cancellation must finish the operation and leave input usable.
props.beginDrag = async () => 'cancel-operation'; props.endDrag = async () => ({})
api.onPointerDown(event(node, 'pointerdown')); await Promise.resolve(); flush()
await api.onPointerUp(event(node, 'pointercancel')); flush()
assert.equal(api.active(), undefined); assert.equal(layers.pieceLayer.listening(), true)
assert.equal(layers.dragLayer.getChildren().length, 0)
// New image/geometry must invalidate old nodes and thumbnail resources.
props.trayOpen = false; api.resize(); flush()
const oldShape = layers.pieceLayer.findOne('.piece-0')
props.snapshot.geometry = 'ClassicJigsaw'; props.snapshot.geometrySeed = 42; props.scene = 'garden'
await api.loadScene(); flush()
assert.notEqual(layers.pieceLayer.findOne('.piece-0'), oldShape)
assert.deepEqual(api.imageSize(), [2048, 1024], 'Working image has bounded pixel area')
const classicShape = layers.pieceLayer.findOne('.piece-0')
props.scene = 'coast'; await api.loadScene(); flush()
assert.notEqual(layers.pieceLayer.findOne('.piece-0'), classicShape)
assert.equal(layers.pieceLayer.getChildren().length, 384)
let lateBegin, staleDrops = 0
props.beginDrag = () => new Promise(resolve => lateBegin = resolve)
props.endDrag = async () => { staleDrops++; return {} }
node = layers.pieceLayer.findOne('.piece-0')
api.pointer(node.getAbsolutePosition().x, node.getAbsolutePosition().y)
api.onPointerDown(event(node, 'pointerdown'))
const oldRelease = api.onPointerUp(event(node, 'pointerup'))
props.snapshot.geometrySeed++; await api.loadScene(); flush()
lateBegin('stale-operation'); await oldRelease; flush()
assert.equal(staleDrops, 0, 'A late begin cannot drop a piece into a replacement puzzle')
layers.stage.destroy()
console.log('PASS: layer isolation, bitmap reuse, stable nodes, remote cleanup, tray hit bounds, concurrent snapshot, delayed/rejected drag, touch cancellation and image/puzzle replacement.')
