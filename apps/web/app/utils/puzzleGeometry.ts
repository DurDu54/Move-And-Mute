import type { PuzzleGeometry } from '~/types/puzzle'

export type Point = { x: number; y: number }
export type PuzzleCell = { column: number; row: number; triangle?: 0 | 1 }

const rectangularLayouts: Record<number, { columns: number; rows: number }> = {
  48: { columns: 8, rows: 6 },
  96: { columns: 12, rows: 8 },
  192: { columns: 16, rows: 12 },
  384: { columns: 24, rows: 16 },
}

const triangleLayouts: Record<number, { columns: number; rows: number }> = {
  48: { columns: 6, rows: 4 },
  96: { columns: 8, rows: 6 },
  192: { columns: 12, rows: 8 },
  384: { columns: 16, rows: 12 },
}

export function puzzleLayout(pieceCount: number, geometry: PuzzleGeometry) {
  if (geometry === 'Triangles') return triangleLayouts[pieceCount] ?? triangleLayouts[96]
  return rectangularLayouts[pieceCount] ?? rectangularLayouts[96]
}

function hash(seed: number, key: string) {
  let value = (seed >>> 0) ^ 2166136261
  for (let index = 0; index < key.length; index++) {
    value = Math.imul(value ^ key.charCodeAt(index), 16777619)
  }
  value ^= value >>> 16
  value = Math.imul(value, 0x7feb352d)
  value ^= value >>> 15
  value = Math.imul(value, 0x846ca68b)
  value ^= value >>> 16
  return (value >>> 0) / 0x100000000
}

function edgePoints(
  seed: number,
  geometry: PuzzleGeometry,
  axis: 'h' | 'v',
  line: number,
  segment: number,
  width: number,
  height: number,
  reverse = false,
): Point[] {
  const steps = geometry === 'Quadrilaterals' ? 1
    : geometry === 'ClassicJigsaw' ? 32
      : geometry === 'Pentagons' ? 3
        : geometry === 'Hexagons' ? 4 : 6
  const scale = Math.min(width, height)
  const amplitude = geometry === 'ClassicJigsaw' ? scale * 0.17
    : geometry === 'ShatteredGlass' ? scale * 0.13
      : geometry === 'Quadrilaterals' ? 0 : scale * 0.1
  const edgeKey = `${axis}:${line}:${segment}`
  const direction = hash(seed, `${edgeKey}:direction`) < 0.5 ? -1 : 1
  const points: Point[] = []
  for (let index = 0; index <= steps; index++) {
    const t = index / steps
    let normal = 0
    if (index !== 0 && index !== steps) {
      if (geometry === 'ClassicJigsaw') {
        const tabStart = 0.28
        const tabEnd = 0.72
        const tabPosition = (t - tabStart) / (tabEnd - tabStart)
        if (tabPosition < 0) {
          const shoulder = Math.max(0, Math.min(1, (t - 0.17) / (tabStart - 0.17)))
          normal = Math.sin(shoulder * Math.PI / 2) * 0.32
        } else if (tabPosition > 1) {
          const shoulder = Math.max(0, Math.min(1, (0.83 - t) / (0.83 - tabEnd)))
          normal = Math.sin(shoulder * Math.PI / 2) * 0.32
        } else {
          const dome = Math.sqrt(Math.max(0, 1 - (tabPosition * 2 - 1) ** 2))
          normal = 0.32 + dome * 0.68
        }
        normal *= direction
      } else {
        normal = hash(seed, `${edgeKey}:${index}`) * 2 - 1
      }
    }
    const offset = normal * amplitude
    points.push(axis === 'h'
      ? { x: t * width, y: offset }
      : { x: offset, y: t * height })
  }
  return reverse ? points.reverse() : points
}

export function piecePath(
  geometry: PuzzleGeometry,
  seed: number,
  pieceCount: number,
  imageSlot: number,
  width: number,
  height: number,
): Point[] {
  const layout = puzzleLayout(pieceCount, geometry)
  if (geometry === 'Triangles') {
    const triangle = (imageSlot % 2) as 0 | 1
    const cellIndex = Math.floor(imageSlot / 2)
    const column = cellIndex % layout.columns
    const row = Math.floor(cellIndex / layout.columns)
    const corners: Point[] = triangle === 0
      ? [{ x: 0, y: 0 }, { x: width, y: 0 }, { x: 0, y: height }]
      : [{ x: width, y: 0 }, { x: width, y: height }, { x: 0, y: height }]
    return corners.map(point => ({ x: point.x - width / 2, y: point.y - height / 2 }))
  }

  const column = imageSlot % layout.columns
  const row = Math.floor(imageSlot / layout.columns)
  const edges = [
    edgePoints(seed, geometry, 'h', row, column, width, height),
    edgePoints(seed, geometry, 'v', column + 1, row, width, height).map(point => ({ x: width + point.x, y: point.y })),
    edgePoints(seed, geometry, 'h', row + 1, column, width, height, true).map(point => ({ x: point.x, y: height + point.y })),
    edgePoints(seed, geometry, 'v', column, row, width, height, true),
  ]
  const outline = edges.flatMap((edge, edgeIndex) => edgeIndex === 0 ? edge : edge.slice(1))
  return outline.map(point => ({ x: point.x - width / 2, y: point.y - height / 2 }))
}

export function pieceCell(geometry: PuzzleGeometry, pieceCount: number, imageSlot: number) {
  const layout = puzzleLayout(pieceCount, geometry)
  if (geometry === 'Triangles') {
    const cellIndex = Math.floor(imageSlot / 2)
    return { column: cellIndex % layout.columns, row: Math.floor(cellIndex / layout.columns), triangle: (imageSlot % 2) as 0 | 1 }
  }
  return { column: imageSlot % layout.columns, row: Math.floor(imageSlot / layout.columns) }
}
