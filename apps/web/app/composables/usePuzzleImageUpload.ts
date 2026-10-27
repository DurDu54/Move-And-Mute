const MAX_PUZZLE_IMAGE_BYTES = 10 * 1024 * 1024
const ALLOWED_PUZZLE_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'] as const

export function usePuzzleImageUpload() {
  function isValidPuzzleImage(file: File) {
    return ALLOWED_PUZZLE_IMAGE_TYPES.includes(file.type as typeof ALLOWED_PUZZLE_IMAGE_TYPES[number]) &&
      file.size > 0 && file.size <= MAX_PUZZLE_IMAGE_BYTES
  }

  async function preparePuzzleImage(file: File): Promise<Blob> {
    if (!isValidPuzzleImage(file)) throw new Error('Unsupported puzzle image or file size.')
    const bitmap = await createImageBitmap(file)
    try {
      const scale = Math.min(1, 3600 / Math.max(bitmap.width, bitmap.height))
      const canvas = document.createElement('canvas')
      canvas.width = Math.max(1, Math.round(bitmap.width * scale))
      canvas.height = Math.max(1, Math.round(bitmap.height * scale))
      const context = canvas.getContext('2d')
      if (!context) throw new Error('Could not prepare the puzzle image.')
      context.drawImage(bitmap, 0, 0, canvas.width, canvas.height)
      const blob = await new Promise<Blob>((resolve, reject) => canvas.toBlob(
        value => value ? resolve(value) : reject(new Error('Could not prepare the puzzle image.')),
        file.type,
        file.type === 'image/png' ? undefined : 0.9,
      ))
      if (!ALLOWED_PUZZLE_IMAGE_TYPES.includes(blob.type as typeof ALLOWED_PUZZLE_IMAGE_TYPES[number]) ||
        blob.size === 0 || blob.size > MAX_PUZZLE_IMAGE_BYTES)
        throw new Error('Prepared puzzle image is too large or unsupported.')
      return blob
    } finally {
      bitmap.close()
    }
  }

  return { isValidPuzzleImage, preparePuzzleImage }
}
