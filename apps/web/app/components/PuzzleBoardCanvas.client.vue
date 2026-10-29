<template>
  <div class="puzzle-canvas-shell">
    <div ref="host" class="puzzle-canvas-host" :aria-label="alt" role="application" />
    <div v-if="showReference" class="reference-viewer" role="dialog" aria-modal="true" :aria-label="referenceAlt">
      <button type="button" class="reference-close" :aria-label="closeReferenceLabel" @click="emit('closeReference')">×</button>
      <img v-if="sceneImage" :src="sceneImage.src" :alt="referenceAlt">
    </div>
    <div v-if="renderError" class="canvas-error" role="status"><p>{{ renderError }}</p><button class="btn" type="button" @click="loadScene">{{ retryImageLabel }}</button></div>
  </div>
</template>

<script setup lang="ts">
import Konva from 'konva'
import { generatePuzzlePieces } from '@svgsketch/core'
import type { PuzzleDrop, PuzzlePiece, PuzzleSnapshot } from '~/types/puzzle'

type RemoteDrag = { x: number; y: number; isOnBoard: boolean; sequence: number }
const props = defineProps<{
  expanded?: boolean; snapshot: PuzzleSnapshot; scene: string; guides: boolean; showReference: boolean; trayOpen: boolean; zoom: number
  remoteDrags: Record<number, RemoteDrag>
  beginDrag: (pieceIndex: number) => Promise<string>
  updateDrag: (pieceIndex: number, operationId: string, x: number, y: number, isOnBoard: boolean) => void
  endDrag: (pieceIndex: number, operationId: string, x: number, y: number, isOnBoard: boolean) => Promise<PuzzleDrop>
  alt: string; referenceAlt: string; closeReferenceLabel: string; imageLoadErrorLabel: string; retryImageLabel: string; moveRejectedLabel: string
}>()
const emit = defineEmits<{ error: [message: string]; closeReference: [] }>()
const host = ref<HTMLDivElement>()
const renderError = ref('')
const tableWidth = 1380, tableHeight = 760
const tableFrame = { x: -30, y: -80, width: 1440, height: 860 }
let boardX = 360, boardY = 120, boardWidth = 660, boardHeight = 440
let stage: Konva.Stage | undefined, boardLayer: Konva.Layer | undefined, boardGroup: Konva.Group | undefined
let pieceLayer: Konva.Layer | undefined, dragLayer: Konva.Layer | undefined, trayLayer: Konva.Layer | undefined
const sceneImage = shallowRef<HTMLImageElement>()
let scenePieceImage: HTMLCanvasElement | undefined
type LibraryPieceGeometry = { path: string; originX: number; originY: number }
const libraryPieceGeometry = new Map<number, LibraryPieceGeometry>()
let sceneLoadVersion = 0
let resizeObserver: ResizeObserver | undefined, viewScale = 1, offsetX = 0, offsetY = 0, tableViewportHeight = 300
let trayPage = 0
let dragHeartbeat: ReturnType<typeof setInterval> | undefined
let activeDrag: { pieceIndex: number; pointerId: number; operationId?: string; beginPromise: Promise<string>; node: Konva.Shape; offsetX: number; offsetY: number; liftOffsetY: number; lastUpdateAt: number; latest: { x: number; y: number; isOnBoard: boolean } } | undefined
const pieceNodes = new Map<number, Konva.Shape>()
const thumbnails = new Map<number, HTMLCanvasElement>()
const visuals = new Map<number, { geometry: LibraryPieceGeometry; path: Path2D; bounds: { left: number; top: number; right: number; bottom: number } }>()
let boardSignature = '', traySignature = ''
let pendingDrop: typeof activeDrag
let lastRemoteIds = new Set<number>()
function resetVisuals() {
  visuals.clear(); thumbnails.clear(); lastRemoteIds.clear(); boardSignature = ''; traySignature = ''
  pieceLayer?.listening(true); trayLayer?.listening(true); dragLayer?.listening(true)
  for (const node of pieceNodes.values()) node.destroy()
  pieceNodes.clear(); trayLayer?.destroyChildren()
}
const sceneSources: Record<string, string> = { forest: '/images/puzzles/alpine-lake-hd.jpg', coast: '/images/puzzles/coast-hd.jpg', garden: '/images/puzzles/garden-hd.jpg' }

onMounted(async () => {
  if (!host.value) return
  stage = new Konva.Stage({ container: host.value, width: 400, height: 300 })
  boardLayer = new Konva.Layer({ listening: false }); boardGroup = new Konva.Group(); pieceLayer = new Konva.Layer(); dragLayer = new Konva.Layer(); trayLayer = new Konva.Layer()
  boardLayer.add(boardGroup); stage.add(boardLayer, pieceLayer, trayLayer, dragLayer)
  for (const layer of [boardLayer, pieceLayer, trayLayer, dragLayer]) layer.getCanvas().setPixelRatio(Math.min(2, window.devicePixelRatio || 1))
  stage.on('pointerdown', onPointerDown); stage.on('pointermove', onPointerMove); stage.on('pointerup pointerupoutside pointercancel', onPointerUp)
  dragHeartbeat = setInterval(keepDragAlive, 2000)
  host.value.addEventListener('lostpointercapture', onLostPointerCapture)
  document.addEventListener('fullscreenchange', resize)
  resizeObserver = new ResizeObserver(resize); resizeObserver.observe(host.value)
  resize(); await loadScene(); draw()
})
watch(() => [props.snapshot.stateVersion, props.snapshot.geometrySeed, props.snapshot.pieces.length], draw)
watch(() => [props.guides, props.zoom, props.expanded], resize, { flush: 'post' })
watch(() => [props.scene, props.snapshot.geometry, props.snapshot.geometrySeed, props.snapshot.pieceCount], async () => { await loadScene(); resize() })
watch(() => props.remoteDrags, applyRemoteDrags)
watch(() => props.trayOpen, () => { trayPage = 0; resize() })
onBeforeUnmount(() => { clearInterval(dragHeartbeat); host.value?.removeEventListener('lostpointercapture', onLostPointerCapture); sceneLoadVersion++; document.removeEventListener('fullscreenchange', resize); resizeObserver?.disconnect(); stage?.destroy(); stage = undefined; sceneImage.value = undefined; scenePieceImage = undefined; libraryPieceGeometry.clear(); resetVisuals(); activeDrag = undefined; pendingDrop = undefined })

async function loadScene() {
  if (!import.meta.client) return
  const requestedScene = props.scene, version = ++sceneLoadVersion
  sceneImage.value = undefined; scenePieceImage = undefined; renderError.value = ''; activeDrag = undefined; pendingDrop = undefined; resetVisuals(); draw()
  const image = new Image(), source = sceneSources[requestedScene] ?? requestedScene
  image.crossOrigin = 'anonymous'
  image.src = source
  try {
    await image.decode()
    if (version !== sceneLoadVersion || requestedScene !== props.scene) return
    const canvas = document.createElement('canvas')
    const ratio = Math.min(1, 2048 / Math.max(image.naturalWidth, image.naturalHeight))
    canvas.width = Math.max(1, Math.round(image.naturalWidth * ratio)); canvas.height = Math.max(1, Math.round(image.naturalHeight * ratio))
    const context = canvas.getContext('2d')
    if (context) { context.filter = 'brightness(1.15) saturate(1.07) contrast(1.02)'; context.drawImage(image, 0, 0, canvas.width, canvas.height) }
    sceneImage.value = image; scenePieceImage = canvas; renderError.value = ''
    loadLibraryPieces(); resetVisuals()
    if (version === sceneLoadVersion) draw()
  } catch { if (version === sceneLoadVersion) renderError.value = props.imageLoadErrorLabel }
}
function loadLibraryPieces() {
  libraryPieceGeometry.clear()
  if (props.snapshot.geometry !== 'ClassicJigsaw') return
  const grid = ({ 48: [6, 8], 96: [8, 12], 192: [12, 16], 384: [16, 24] } as Record<number, [number, number]>)[props.snapshot.pieceCount]
  if (!grid) return
  const [rows, columns] = grid
  const pieces = generatePuzzlePieces({ x: 0, y: 0, width: boardWidth, height: boardHeight }, {
    rows, cols: columns, style: 'classic', tabDepthPercent: 24, tabPattern: 'random', seed: props.snapshot.geometrySeed,
  })
  for (const piece of pieces) {
    const imageSlot = piece.row * columns + piece.col
    libraryPieceGeometry.set(imageSlot, {
      path: piece.d,
      originX: boardWidth * (piece.col + .5) / columns,
      originY: boardHeight * (piece.row + .5) / rows,
    })
  }
}
function resize() {
  if (!stage || !host.value) return
  const width = Math.max(280, host.value.clientWidth)
  const isFullscreen = props.expanded || (document.fullscreenElement?.contains(host.value) ?? false)
  const stageHeight = isFullscreen
    ? Math.max(1, host.value.clientHeight)
    : width <= 760
      ? Math.max(360, Math.min(560, window.innerHeight * .62, width * .62))
      : Math.max(180, Math.min(680, window.innerHeight * .74, width * .62))
  const trayHeight = props.trayOpen
    ? Math.min(150, Math.max(0, stageHeight - (isFullscreen ? 120 : 180)))
    : 0
  // Keep the canvas footprint stable while the tray is toggled. Only its
  // internal play area changes, so the room/sidebar do not jump vertically.
  tableViewportHeight = stageHeight - trayHeight
  stage.size({ width, height: stageHeight })
  boardX = props.snapshot.boardX; boardY = props.snapshot.boardY
  boardWidth = props.snapshot.boardWidth; boardHeight = props.snapshot.boardHeight
  const zoomScale = Math.max(.6, Math.min(1.6, props.zoom / 100))
  if (props.trayOpen) {
    // With pieces in the tray, focus the camera on the target board so it uses
    // the full play area. Piece positions remain in server world coordinates.
    viewScale = Math.min(width * .92 / boardWidth, tableViewportHeight * .92 / boardHeight) * Math.max(1, zoomScale)
    offsetX = (width - boardWidth * viewScale) / 2 - boardX * viewScale
    offsetY = (tableViewportHeight - boardHeight * viewScale) / 2 - boardY * viewScale
  } else {
    // With the tray closed, show the complete fixed table so the scattered
    // pieces and the smaller target board stay visible together.
    viewScale = Math.min(width / tableFrame.width, tableViewportHeight / tableFrame.height) * zoomScale
    offsetX = (width - tableFrame.width * viewScale) / 2 - tableFrame.x * viewScale
    offsetY = (tableViewportHeight - tableFrame.height * viewScale) / 2 - tableFrame.y * viewScale
  }
  const pos = { x: offsetX, y: offsetY }
  for (const group of [boardGroup, pieceLayer]) { group?.position(pos); group?.scale({ x: viewScale, y: viewScale }) }
  // A viewport/zoom/tray change must not change a held piece's world drop.
  for (const drag of [activeDrag, pendingDrop]) {
    if (!drag) continue
    const position = { x: offsetX + drag.latest.x * viewScale, y: offsetY + drag.latest.y * viewScale }
    drag.node.position(position); drag.node.scale({ x: viewScale, y: viewScale })
    const pointer = stage.getPointerPosition()
    if (drag === activeDrag && pointer) {
      drag.offsetX = pointer.x - position.x
      drag.offsetY = pointer.y - position.y - drag.liftOffsetY
    }
  }
  draw()
}
function draw() {
  if (!stage || !boardGroup || !boardLayer || !pieceLayer || !trayLayer || !dragLayer) return
  boardX = props.snapshot.boardX; boardY = props.snapshot.boardY
  boardWidth = props.snapshot.boardWidth; boardHeight = props.snapshot.boardHeight
  const signature = `${props.snapshot.geometrySeed}:${boardX}:${boardY}:${boardWidth}:${boardHeight}:${props.guides}`
  if (boardSignature !== signature) {
    boardSignature = signature
    boardGroup.destroyChildren()
    boardGroup.add(new Konva.Rect({ x: 0, y: 0, width: tableWidth, height: tableHeight, fill: '#e8e8df', listening: false }))
    boardGroup.add(new Konva.Rect({ x: boardX, y: boardY, width: boardWidth, height: boardHeight, fill: '#f4f3ec', stroke: '#768579', strokeWidth: 2, listening: false }))
    if (props.guides) boardGroup.add(new Konva.Shape({
      x: boardX, y: boardY, width: boardWidth, height: boardHeight, listening: false,
      sceneFunc(context) {
        const raw = context._context
        raw.save(); raw.strokeStyle = '#fff8'; raw.lineWidth = 1
        for (const piece of props.snapshot.pieces) {
          raw.stroke(pieceVisual(piece).path)
        }
        raw.restore()
      },
    }))
  }
  if (!scenePieceImage) return
  syncPieces()
  syncTray()
  applyRemoteDrags()
}
function syncPieces() {
  if (!pieceLayer) return
  for (const piece of props.snapshot.pieces) {
    const id = piece.pieceIndex
    if (activeDrag?.pieceIndex === id || pendingDrop?.pieceIndex === id || props.remoteDrags[id]) continue
    const visible = !props.trayOpen || piece.isOnBoard || piece.isPlaced
    let node = pieceNodes.get(id)
    if (!visible) { if (node) { node.destroy(); pieceNodes.delete(id) }; continue }
    if (node && node.getAttr('placed') !== piece.isPlaced) { node.destroy(); pieceNodes.delete(id); node = undefined }
    if (!node) { node = createPieceShape(piece, 1); pieceNodes.set(id, node) }
    if (node.getLayer() !== pieceLayer) node.moveTo(pieceLayer)
    node.scale({ x: 1, y: 1 }); node.position({ x: piece.x, y: piece.y })
  }
}
function syncTray() {
  if (!stage || !trayLayer) return
  const pieces = props.snapshot.pieces.filter(piece => !piece.isOnBoard && !piece.isPlaced)
  const signature = `${props.trayOpen}:${trayPage}:${stage.width()}:${stage.height()}:${tableViewportHeight}:${pieces.map(piece => piece.pieceIndex).join(',')}`
  if (signature === traySignature) return
  traySignature = signature
  trayLayer.destroyChildren()
  if (props.trayOpen) drawTray()
}

function drawTray() {
  if (!stage || !trayLayer) return
  const width = stage.width(), y = tableViewportHeight, height = stage.height() - y
  const pieces = props.snapshot.pieces.filter(piece => !piece.isOnBoard && !piece.isPlaced)
  const columns = Math.max(2, Math.min(5, Math.floor((width - 104) / 56))), rows = 2, pageSize = columns * rows
  const pages = Math.max(1, Math.ceil(pieces.length / pageSize))
  trayPage = Math.min(trayPage, pages - 1)
  trayLayer.add(new Konva.Rect({ x: 0, y, width, height, fill: '#e8e8df', listening: false }))
  trayLayer.add(new Konva.Line({ points: [0, y, width, y], stroke: '#d7d8cf', strokeWidth: 1, listening: false }))
  const button = (x: number, symbol: string, action: string, disabled: boolean) => {
    const group = new Konva.Group({ x, y: y + 54, name: `tray-action-${action}` })
    group.setAttr('trayAction', action)
    group.add(new Konva.Rect({ width: 44, height: 44, cornerRadius: 8, fill: '#fffdf7', stroke: '#d7d8cf', opacity: disabled ? .45 : 1 }))
    group.add(new Konva.Text({ x: 0, y: 2, width: 44, height: 40, text: symbol, align: 'center', verticalAlign: 'middle', fontSize: 21, fill: '#34443a', listening: false }))
    trayLayer!.add(group)
  }
  button(2, '‹', 'previous', trayPage === 0)
  button(width - 46, '›', 'next', trayPage >= pages - 1)
  trayLayer.add(new Konva.Text({ x: 42, y: y + 10, width: width - 84, height: 18,
    text: `${pieces.length} · ${trayPage + 1}/${pages}`, align: 'center', fontSize: 11, fill: '#66736a', listening: false }))

  const visible = pieces.slice(trayPage * pageSize, (trayPage + 1) * pageSize)
  const slotWidth = (width - 104) / columns, rowHeight = 54
  visible.forEach((piece, index) => {
    const column = index % columns, row = Math.floor(index / columns)
    const icon = createTrayThumbnail(piece)
    const image = new Konva.Image({ image: icon, x: 52 + slotWidth * (column + .5) - 26, y: y + 34 + rowHeight * (row + .5) - 26, width: 52, height: 52, shadowColor: '#17291f', shadowBlur: 4, shadowOpacity: .2 })
    image.visible(!props.remoteDrags[piece.pieceIndex] && activeDrag?.pieceIndex !== piece.pieceIndex && pendingDrop?.pieceIndex !== piece.pieceIndex); image.setAttr('pieceIndex', piece.pieceIndex); image.setAttr('inTray', true); image.name(`puzzle-piece piece-${piece.pieceIndex}`); trayLayer!.add(image)
  })
}
function createTrayThumbnail(piece: PuzzlePiece) {
  const cached = thumbnails.get(piece.pieceIndex); if (cached) return cached
  const size = 72, canvas = document.createElement('canvas')
  canvas.width = size; canvas.height = size
  const context = canvas.getContext('2d')
  if (!context) return canvas
  const { path, bounds: { left, right, top, bottom } } = pieceVisual(piece)
  const scale = Math.min(50 / Math.max(1, right - left), 50 / Math.max(1, bottom - top))
  const crop = scenePieceImage ? imageCrop(scenePieceImage, boardWidth / boardHeight) : null
  context.save(); context.translate(size / 2, size / 2); context.scale(scale, scale); context.translate(-(left + right) / 2, -(top + bottom) / 2)
  context.clip(path)
  if (scenePieceImage && crop) context.drawImage(scenePieceImage, crop.x, crop.y, crop.width, crop.height, 0, 0, boardWidth, boardHeight)
  else { context.fillStyle = '#87a18d'; context.fill(path) }
  context.restore(); context.save(); context.translate(size / 2, size / 2); context.scale(scale, scale); context.translate(-(left + right) / 2, -(top + bottom) / 2)
  context.strokeStyle = '#fffdf5'; context.lineWidth = 2 / scale; context.lineJoin = 'round'; context.stroke(path); context.restore()
  thumbnails.set(piece.pieceIndex, canvas)
  return canvas
}
function pieceVisual(piece: PuzzlePiece) {
  let visual = visuals.get(piece.pieceIndex)
  if (!visual) {
    const geometry = visualGeometry(piece)
    const numbers = (geometry.path.match(/-?\d+(?:\.\d+)?/g) ?? []).map(Number)
    const xs = numbers.filter((_, index) => index % 2 === 0), ys = numbers.filter((_, index) => index % 2 === 1)
    visual = { geometry, path: new Path2D(geometry.path), bounds: { left: Math.min(...xs), top: Math.min(...ys), right: Math.max(...xs), bottom: Math.max(...ys) } }
    visuals.set(piece.pieceIndex, visual)
  }
  return visual
}
function createPieceShape(piece: PuzzlePiece, scale: number) {
  const { geometry, path, bounds } = pieceVisual(piece)
  const crop = scenePieceImage ? imageCrop(scenePieceImage, boardWidth / boardHeight) : null
  const shape = new Konva.Shape({
    x: 0, y: 0, scaleX: scale, scaleY: scale, listening: !piece.isPlaced,
    fill: '#fff', perfectDrawEnabled: false, shadowForStrokeEnabled: false,
    sceneFunc(context) {
      const raw = context._context
      raw.save(); raw.translate(-geometry.originX, -geometry.originY); raw.clip(path)
      if (scenePieceImage && crop) raw.drawImage(scenePieceImage, crop.x, crop.y, crop.width, crop.height, 0, 0, boardWidth, boardHeight)
      else { raw.fillStyle = '#87a18d'; raw.fill(path) }
      raw.restore(); raw.save(); raw.translate(-geometry.originX, -geometry.originY)
      raw.strokeStyle = piece.isPlaced ? '#355d48' : '#fffdf5'; raw.lineJoin = 'round'; raw.lineCap = 'round'; raw.lineWidth = piece.isPlaced ? 1.4 : 2; raw.stroke(path); raw.restore()
    },
    hitFunc(context, shape) {
      context.beginPath()
      context.rect(bounds.left - geometry.originX, bounds.top - geometry.originY,
        Math.max(1, bounds.right - bounds.left), Math.max(1, bounds.bottom - bounds.top))
      context.fillStrokeShape(shape)
    },
    name: `puzzle-piece piece-${piece.pieceIndex}`,
    pieceIndex: piece.pieceIndex, placed: piece.isPlaced,
  })
  // Rasterize only the piece's bounds once, not the full board on every frame.
  shape.cache({ x: bounds.left - geometry.originX - 2, y: bounds.top - geometry.originY - 2,
    width: bounds.right - bounds.left + 4, height: bounds.bottom - bounds.top + 4, pixelRatio: 2 })
  return shape
}
function visualGeometry(piece: PuzzlePiece): LibraryPieceGeometry {
  return props.snapshot.geometry === 'ClassicJigsaw' ? libraryPieceGeometry.get(piece.imageSlot) ?? piece : piece
}
function imageCrop(image: { width: number; height: number }, aspect: number) {
  const sourceAspect = image.width / image.height
  if (sourceAspect > aspect) { const width = image.height * aspect; return { x: (image.width - width) / 2, y: 0, width, height: image.height } }
  const height = image.width / aspect; return { x: 0, y: (image.height - height) / 2, width: image.width, height }
}
function applyRemoteDrags() {
  if (!stage || !dragLayer || !scenePieceImage) return
  const remoteIds = new Set(Object.keys(props.remoteDrags).map(Number))
  if ([...lastRemoteIds].some(id => !remoteIds.has(id))) syncPieces()
  lastRemoteIds = remoteIds
  for (const [pieceId, drag] of Object.entries(props.remoteDrags)) {
    const id = Number(pieceId), piece = props.snapshot.pieces.find(item => item.pieceIndex === id)
    if (!piece || activeDrag?.pieceIndex === id || pendingDrop?.pieceIndex === id) continue
    let shape = pieceNodes.get(id)
    if (!shape) { shape = createPieceShape(piece, 1); pieceNodes.set(id, shape) }
    if (shape.getLayer() !== dragLayer) shape.moveTo(dragLayer)
    shape.scale({ x: viewScale, y: viewScale })
    shape.position({ x: offsetX + drag.x * viewScale, y: offsetY + drag.y * viewScale })
  }
  // Hide the original tray icon while either player holds its piece.
  for (const node of trayLayer?.getChildren() ?? []) {
    const id = node.getAttr('pieceIndex')
    if (typeof id === 'number') node.visible(!props.remoteDrags[id] && activeDrag?.pieceIndex !== id && pendingDrop?.pieceIndex !== id)
  }
  // Konva schedules only layers whose nodes changed. Never invalidate the stage
  // for a drag: that redraws every static piece and the board's guide paths.
}

function screenToWorld(point: { x: number; y: number }) { return { x: (point.x - offsetX) / viewScale, y: (point.y - offsetY) / viewScale } }
function onPointerDown(event: Konva.KonvaEventObject<PointerEvent>) {
  if (!stage || !dragLayer || activeDrag || pendingDrop || !scenePieceImage) return
  const pointerId = event.evt.pointerId, pointer = stage.getPointerPosition()
  if (!pointer) return
  const target = event.evt.target as Element & { setPointerCapture?: (pointerId: number) => void }
  target.setPointerCapture?.(pointerId)
  const action = event.target.getAttr('trayAction') ?? event.target.getParent()?.getAttr('trayAction')
  if (action === 'previous' && trayPage > 0) { trayPage--; draw(); return }
  if (action === 'next') { trayPage++; draw(); return }
  const pieceIndex = event.target.getAttr('pieceIndex'), piece = props.snapshot.pieces.find(item => item.pieceIndex === pieceIndex)
  if (typeof pieceIndex !== 'number' || !piece || piece.isPlaced) return
  let node = event.target as Konva.Shape
  const isInTray = node.getAttr('inTray') === true
  const nodeAbsolute = node.getAbsolutePosition()
  const absolute = isInTray
    ? { x: nodeAbsolute.x + node.width() * node.scaleX() / 2, y: nodeAbsolute.y + node.height() * node.scaleY() / 2 }
    : nodeAbsolute
  const offsetX = pointer.x - absolute.x, offsetY = pointer.y - absolute.y
  const liftOffsetY = event.evt.pointerType === 'touch' ? 52 : 0
  const liftedPosition = { x: absolute.x, y: absolute.y - liftOffsetY }
  if (isInTray) {
    node.hide()
    node = createPieceShape(piece, 1)
    pieceNodes.set(pieceIndex, node)
    node.setAttr('pieceIndex', pieceIndex)
    dragLayer.add(node)
    node.position(liftedPosition)
  } else {
    node.moveTo(dragLayer); node.position(liftedPosition)
  }
  node.scale({ x: viewScale, y: viewScale })
  pieceLayer?.listening(false); trayLayer?.listening(false); dragLayer.listening(false)
  const beginPromise = props.beginDrag(pieceIndex)
  const world = screenToWorld(liftedPosition)
  activeDrag = { pieceIndex, pointerId, beginPromise, node, offsetX, offsetY, liftOffsetY, lastUpdateAt: 0,
    latest: { x: world.x, y: world.y, isOnBoard: isInBoard(world.x, world.y) } }
  const started = activeDrag
  void beginPromise.then(operationId => {
    if (activeDrag !== started) return
    started.operationId = operationId; started.lastUpdateAt = performance.now()
    props.updateDrag(pieceIndex, operationId, started.latest.x, started.latest.y, started.latest.isOnBoard)
  }).catch(() => {
    if (activeDrag !== started) return
    activeDrag = undefined; pieceLayer?.listening(true); trayLayer?.listening(true); dragLayer?.listening(true); draw()
    emit('error', props.moveRejectedLabel)
  })
}
function keepDragAlive() {
  // The server's drag lease is ten seconds. Keep a stationary hold alive without
  // adding render work or sending movement at the browser's pointer frequency.
  const drag = activeDrag, now = performance.now()
  if (!drag?.operationId || now - drag.lastUpdateAt < 2000) return
  drag.lastUpdateAt = now
  props.updateDrag(drag.pieceIndex, drag.operationId, drag.latest.x, drag.latest.y, drag.latest.isOnBoard)
}
function isInBoard(x: number, y: number) {
  return x >= boardX && x <= boardX + boardWidth && y >= boardY && y <= boardY + boardHeight
}
function onPointerMove(event: Konva.KonvaEventObject<PointerEvent>) {
  if (!stage || !activeDrag || activeDrag.pointerId !== event.evt.pointerId) return
  const pointer = stage.getPointerPosition(); if (!pointer) return
  const screenX = pointer.x - activeDrag.offsetX, screenY = pointer.y - activeDrag.offsetY - activeDrag.liftOffsetY
  activeDrag.node.position({ x: screenX, y: screenY })
  const world = screenToWorld({ x: screenX, y: screenY })
  const isOnBoard = isInBoard(world.x, world.y)
  activeDrag.latest = { x: world.x, y: world.y, isOnBoard }
  const now = performance.now()
  if (activeDrag.operationId && now - activeDrag.lastUpdateAt >= 50) {
    activeDrag.lastUpdateAt = now
    props.updateDrag(activeDrag.pieceIndex, activeDrag.operationId, world.x, world.y, isOnBoard)
  }
  dragLayer?.batchDraw()
}
function onLostPointerCapture(event: PointerEvent) {
  if (stage && activeDrag?.pointerId === event.pointerId) void onPointerUp({ evt: event } as Konva.KonvaEventObject<PointerEvent>)
}
async function onPointerUp(event: Konva.KonvaEventObject<PointerEvent>) {
  const pointerId = event.evt.pointerId
  if (activeDrag && activeDrag.pointerId !== pointerId) return
  if (!activeDrag) return
  // Include the release coordinate even when the browser coalesces the final move.
  if (event.evt.type === 'pointerup') onPointerMove(event)
  const drag = activeDrag; activeDrag = undefined; pendingDrop = drag
  pieceLayer?.listening(true); trayLayer?.listening(true); dragLayer?.listening(true)
  try {
    const operationId = drag.operationId ?? await drag.beginPromise
    if (pendingDrop !== drag) return
    await props.endDrag(drag.pieceIndex, operationId, drag.latest.x, drag.latest.y, drag.latest.isOnBoard)
  } catch { emit('error', props.moveRejectedLabel) }
  finally { if (pendingDrop === drag) { pendingDrop = undefined; draw() } }
}
</script>

<style scoped>
.puzzle-canvas-shell { position: relative; width: 100%; margin: 0; }
.puzzle-canvas-host { width: 100%; overflow: hidden; border-radius: 8px; background: #e8e8df; touch-action: none; user-select: none; }
.tray-controls { display: flex; align-items: center; justify-content: center; gap: 18px; min-height: 42px; color: var(--muted); font-size: 11px; }
.tray-controls button { width: 30px; height: 28px; border: 1px solid var(--line); border-radius: 8px; background: var(--surface); font-size: 19px; line-height: 1; }
.tray-controls button:disabled { opacity: .4; }
.canvas-error { margin: 4px 0; color: var(--red); text-align: center; font-size: 11px; }
.reference-viewer { position: absolute; z-index: 5; inset: 0; display: grid; place-items: center; padding: 28px; border-radius: 8px; background: #17231feF; }
.reference-viewer img { display: block; width: min(100%, 900px); max-height: 100%; border-radius: 10px; object-fit: contain; box-shadow: 0 16px 48px #0006; }
.reference-close { position: absolute; z-index: 1; top: 10px; right: 10px; width: 36px; height: 36px; border: 1px solid #ffffff55; border-radius: 50%; background: #17231fcc; color: white; font-size: 24px; line-height: 1; }
</style>
