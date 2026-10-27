export type PuzzleGeometry = 'ClassicJigsaw' | 'Triangles' | 'Quadrilaterals' | 'Pentagons' | 'Hexagons' | 'ShatteredGlass'

export type PuzzlePiece = {
  pieceIndex: number
  imageSlot: number
  path: string
  originX: number
  originY: number
  x: number
  y: number
  isOnBoard: boolean
  isPlaced: boolean
}

export type PuzzleSnapshot = {
  geometry: PuzzleGeometry
  geometrySeed: number
  boardX: number
  boardY: number
  boardWidth: number
  boardHeight: number
  pieceCount: number
  placedCount: number
  stateVersion: number
  createdAtUtc: string
  completedAtUtc: string | null
  pieces: PuzzlePiece[]
}

export type PuzzleDrop = {
  pieceIndex: number
  isOnBoard: boolean
  isPlaced: boolean
  x: number
  y: number
  placedCount: number
  stateVersion: number
  completedAtUtc: string | null
}

export type RoomMember = {
  id: string
  displayName: string
  joinedAtUtc: string
  isConnected: boolean
  isOwner: boolean
  seatReservedUntilUtc: string | null
  voiceStatus: 'NotRequested' | 'PendingApproval' | 'Approved'
}

export type RoomSnapshot = {
  code: string
  name: string
  capacity: number
  visibility: 'Private' | 'Public'
  geometry: PuzzleGeometry
  pieceCount: number
  showPlacementGuides: boolean
  isPieceTrayOpen: boolean
  imagePreset: string
  nextPuzzleGeometry: PuzzleGeometry
  nextPuzzlePieceCount: number
  nextPuzzleShowPlacementGuides: boolean
  nextPuzzleImagePreset: string
  createdAtUtc: string
  ownerHandoffDueAtUtc: string | null
  members: RoomMember[]
  pendingRoomRejoins?: Array<{ memberId: string; displayName: string; requestedAtUtc: string }>
}

export type RoomMemberResult = {
  room: RoomSnapshot
  puzzle: PuzzleSnapshot
  memberId: string
  isOwner: boolean
}

export type RoomChatMessageSnapshot = {
  id: string
  senderMemberId: string
  displayName: string
  content: string
  createdAtUtc: string
}
