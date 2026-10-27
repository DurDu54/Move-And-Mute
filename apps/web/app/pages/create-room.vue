<template>
  <div>
    <SiteHeader />
    <main class="page-shell create-page">
      <NuxtLink class="back-link" :to="localePath('/')">← {{ t('create.back') }}</NuxtLink>
      <div class="page-intro">
        <h1 class="page-title">{{ t('create.title') }}</h1>
        <p class="page-description">{{ t('create.description') }}</p>
      </div>

      <div class="create-layout">
        <div class="create-form" :inert="isCreating">
          <section class="card form-section">
            <div class="section-topline"><div><h2 class="section-heading">{{ t('create.roomSection') }}</h2><p class="section-note">{{ t('create.roomHelp', { nickname }) }}</p></div></div>
            <div class="form-grid">
              <div>
                <label class="form-label" for="room-name">{{ t('create.roomName') }}</label>
                <input id="room-name" v-model="roomName" class="form-control" :class="{ invalid: roomNameError }" maxlength="48" :placeholder="t('create.roomNamePlaceholder')">
                <p v-if="roomNameError" class="form-error" role="alert">{{ t('create.roomNameError') }}</p>
              </div>
              <div>
                <label class="form-label" for="capacity">{{ t('create.capacity') }}</label>
                <select id="capacity" v-model.number="capacity" class="form-control">
                  <option v-for="size in [2, 3, 4, 5, 6, 8]" :key="size" :value="size">{{ size }} {{ t('shared.people') }}</option>
                </select>
              </div>
            </div>
            <fieldset class="choice-fieldset">
              <legend class="form-label">{{ t('create.access') }}</legend>
              <div class="choice-grid two">
                <button type="button" class="choice-button" :class="{ selected: isPrivate }" @click="isPrivate = true">♙　✓ {{ t('create.private') }}</button>
                <button type="button" class="choice-button" :class="{ selected: !isPrivate }" @click="isPrivate = false">◎　{{ t('create.public') }}</button>
              </div>
              <p class="form-help">{{ isPrivate ? t('create.privateHelp') : t('create.publicHelp') }}</p>
            </fieldset>
          </section>

          <section class="card form-section puzzle-options">
            <h2 class="section-heading">{{ t('create.puzzleSection') }}</h2>
            <p class="section-note">{{ t('create.puzzleHelp') }}</p>
            <div class="image-tab-row">
              <button type="button" class="text-tab" :class="{ active: imageMode === 'presets' }" @click="imageMode = 'presets'">{{ t('create.presets') }}</button>
              <button type="button" class="text-tab" :class="{ active: imageMode === 'upload' }" @click="imageMode = 'upload'">↑ {{ t('create.upload') }}</button>
            </div>
            <div v-if="imageMode === 'presets'" class="scene-grid">
              <button v-for="scene in scenes" :key="scene.id" type="button" class="scene-option" :class="{ selected: selectedScene === scene.id }" @click="selectedScene = scene.id">
                <PuzzleArtwork :scene="scene.id" :show-grid="false" :alt="t(scene.nameKey)" />
                <span>{{ t(scene.nameKey) }}</span>
              </button>
            </div>
            <div v-else class="upload-box" :class="{ dragging: isFileDragging }" @dragover.prevent="isFileDragging = true" @dragleave.prevent="isFileDragging = false" @drop.prevent="dropImageFile">
              <input ref="fileInput" class="sr-only" type="file" accept="image/jpeg,image/png,image/webp" @change="selectFile">
              <template v-if="!selectedFile">
                <span class="upload-icon">▧</span>
                <strong>{{ t('create.uploadPrompt') }}</strong>
                <span class="form-help">{{ t('create.uploadRules') }}</span>
                <span v-if="uploadError" class="form-error" role="alert">{{ uploadError }}</span>
                <button type="button" class="btn" @click="fileInput?.click()">{{ t('create.chooseImage') }}</button>
              </template>
              <template v-else>
                <strong>{{ selectedFile.name }}</strong>
                <span v-if="uploadError" class="form-error" role="alert">{{ uploadError }}</span>
                <span v-else class="form-help">{{ t('create.uploadPending') }}</span>
                <button type="button" class="btn" @click="fileInput?.click()">{{ t('create.chooseAnother') }}</button>
              </template>
            </div>

            <fieldset class="choice-fieldset">
              <legend class="form-label">{{ t('create.geometry') }}</legend>
              <div class="choice-grid geometries">
                <button v-for="item in geometries" :key="item.id" type="button" class="choice-button" :class="{ selected: geometry === item.id }" @click="geometry = item.id"><span aria-hidden="true">{{ item.icon }}</span>{{ t(item.nameKey) }}</button>
              </div>
            </fieldset>

            <fieldset class="choice-fieldset">
              <legend class="form-label">{{ t('create.pieceCount') }}</legend>
              <div class="choice-grid counts">
                <button v-for="count in pieceCounts" :key="count" type="button" class="choice-button" :class="{ selected: pieces === count }" @click="pieces = count">{{ count }} {{ t('shared.pieces') }}</button>
              </div>
            </fieldset>

            <div class="toggle-row">
              <div><strong>{{ t('create.guides') }}</strong><p class="form-help">{{ t('create.guidesHelp') }}</p></div>
              <button type="button" role="switch" :aria-checked="showGuides" class="toggle" :class="{ on: showGuides }" @click="showGuides = !showGuides"><span /></button>
            </div>
          </section>
        </div>

        <aside class="summary-card card-muted">
          <h2 class="section-heading">{{ t('create.previewTitle') }}</h2>
          <PuzzleArtwork :scene="selectedScene" :image-src="imageMode === 'upload' && selectedImagePreviewUrl ? selectedImagePreviewUrl : undefined" :show-grid="false" :alt="t('create.previewAlt')" />
          <h3>{{ roomName || t('create.roomNamePlaceholder') }}</h3>
          <p class="summary-scene">{{ imageMode === 'upload' && selectedFile ? t('create.upload') : t(sceneNameKey) }} · {{ t(geometryNameKey) }}</p>
          <div class="summary-details"><span>{{ pieces }} {{ t('shared.pieces') }} · {{ t('create.maxPlayers', { capacity }) }}</span><span>{{ isPrivate ? t('create.private') : t('create.public') }} · {{ showGuides ? t('create.guidesOn') : t('create.guidesOff') }}</span></div>
          <hr>
          <p class="summary-copy">{{ t('create.summaryCopy') }}</p>
          <button type="button" class="btn btn-primary btn-block" :disabled="!canCreateRoom" @click="createRoom">{{ isCreating ? '…　' : '→　' }}{{ createdRoomCode ? t('create.finishRoom') : t('create.createButton') }}</button>
          <p v-if="createError" class="form-error" role="alert">{{ createError }}</p>
          <NuxtLink v-if="createdRoomCode" class="created-room-link" :to="roomPath(createdRoomCode)">{{ t('create.openCreatedRoom') }} →</NuxtLink>
          <p class="prototype-note">{{ imageMode === 'upload' && selectedFile ? t('create.uploadReady') : t('create.connectedNote') }}</p>
        </aside>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
definePageMeta({
  i18n: {
    paths: {
      en: '/create-room',
      tr: '/oda-olustur',
      es: '/crear-sala',
    },
  },
})

const { t, locale } = useI18n()
const localePath = useLocalePath()
const api = useMoveAndMuteApi()
const { isValidPuzzleImage, preparePuzzleImage } = usePuzzleImageUpload()
const guestPreferences = useGuestPreferences()
const { nickname } = guestPreferences
const roomName = ref('')
const roomNameError = computed(() => roomName.value.trim().length > 0 && roomName.value.trim().length < 3)
const capacity = ref(4)
const isPrivate = ref(true)
const selectedScene = ref<'forest' | 'coast' | 'garden'>('forest')
const imageMode = ref<'presets' | 'upload'>('presets')
const geometry = ref('classic')
const pieces = ref(96)
const showGuides = ref(true)
const fileInput = ref<HTMLInputElement>()
const selectedFile = ref<File>()
const selectedImagePreviewUrl = ref('')
const createdRoomCode = ref('')
const uploadedImagePreset = ref('')
const uploadError = ref('')
const createError = ref('')
const isFileDragging = ref(false)
const isCreating = ref(false)
const canCreateRoom = computed(() => !isCreating.value && !roomNameError.value && roomName.value.trim().length >= 3 &&
  (imageMode.value === 'presets' || Boolean(selectedFile.value)))
const scenes = [
  { id: 'forest' as const, nameKey: 'scenes.lake' },
  { id: 'coast' as const, nameKey: 'scenes.coast' },
  { id: 'garden' as const, nameKey: 'scenes.garden' },
]
const geometries = [
  { id: 'classic', icon: '✣', nameKey: 'geometry.classic' },
  { id: 'triangles', icon: '△', nameKey: 'geometry.triangles' },
  { id: 'quadrilaterals', icon: '□', nameKey: 'geometry.quadrilaterals' },
  { id: 'pentagons', icon: '⬠', nameKey: 'geometry.pentagons' },
  { id: 'hexagons', icon: '⬡', nameKey: 'geometry.hexagons' },
  { id: 'shattered', icon: '◈', nameKey: 'geometry.shattered' },
]
const pieceCounts = [48, 96, 192, 384]
const sceneNameKey = computed(() => scenes.find(scene => scene.id === selectedScene.value)?.nameKey ?? 'scenes.lake')
const geometryNameKey = computed(() => geometries.find(item => item.id === geometry.value)?.nameKey ?? 'geometry.classic')

usePublicSeo({ title: () => t('seo.createTitle'), description: () => t('seo.createDescription') })

onMounted(guestPreferences.load)
onBeforeUnmount(() => {
  if (selectedImagePreviewUrl.value.startsWith('blob:')) URL.revokeObjectURL(selectedImagePreviewUrl.value)
})

const roomPath = (roomCode: string) => `${locale.value === 'tr' ? '/oda/' : locale.value === 'es' ? '/sala/' : '/room/'}${roomCode}`

function selectFile(event: Event) {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  input.value = ''
  acceptImageFile(file)
}

function dropImageFile(event: DragEvent) {
  isFileDragging.value = false
  acceptImageFile(event.dataTransfer?.files?.[0])
}

function acceptImageFile(file?: File) {
  if (isCreating.value) return
  uploadError.value = ''
  if (!file) return
  if (!isValidPuzzleImage(file)) {
    uploadError.value = t('create.uploadError')
    selectedFile.value = undefined
    if (selectedImagePreviewUrl.value.startsWith('blob:')) URL.revokeObjectURL(selectedImagePreviewUrl.value)
    selectedImagePreviewUrl.value = ''
    uploadedImagePreset.value = ''
    return
  }
  if (selectedImagePreviewUrl.value.startsWith('blob:')) URL.revokeObjectURL(selectedImagePreviewUrl.value)
  selectedFile.value = file
  selectedImagePreviewUrl.value = URL.createObjectURL(file)
  uploadedImagePreset.value = ''
}

async function createRoom() {
  if (!canCreateRoom.value) return
  guestPreferences.rememberNickname(nickname.value)
  isCreating.value = true
  createError.value = ''
  try {
    const isRoomSetupRetry = Boolean(createdRoomCode.value)
    const geometryNames: Record<string, string> = {
      classic: 'ClassicJigsaw', triangles: 'Triangles', quadrilaterals: 'Quadrilaterals',
      pentagons: 'Pentagons', hexagons: 'Hexagons', shattered: 'ShatteredGlass',
    }
    let imageBlob: Blob | undefined
    if (imageMode.value === 'upload' && selectedFile.value && !uploadedImagePreset.value) {
      try { imageBlob = await preparePuzzleImage(selectedFile.value) }
      catch {
        uploadError.value = t('create.imageReadError')
        return
      }
    }
    let code = createdRoomCode.value
    if (isRoomSetupRetry) {
      // A server restart may have released the owner's connection while the
      // selected file remained on this page. Restore the same seat before retrying.
      await api.request(`/api/rooms/${encodeURIComponent(code)}/resume`, { method: 'POST' })
    }
    if (!code) {
      const result = await api.request<{ room: { code: string } }>('/api/rooms', {
        method: 'POST',
        body: {
          name: roomName.value.trim(),
          capacity: capacity.value,
          visibility: isPrivate.value ? 'Private' : 'Public',
          geometry: geometryNames[geometry.value],
          pieceCount: pieces.value,
          showPlacementGuides: showGuides.value,
          imagePreset: selectedScene.value,
          ownerDisplayName: nickname.value.trim() || t('shared.guest'),
        },
      })
      code = result.room.code
      createdRoomCode.value = code
    }

    let imagePreset = selectedScene.value
    if (imageMode.value === 'upload' && selectedFile.value) {
      if (!uploadedImagePreset.value) {
        const uploaded = await api.request<{ imagePreset: string }>(
          `/api/rooms/${encodeURIComponent(code)}/images`,
          { method: 'POST', body: imageBlob!, headers: { 'Content-Type': imageBlob!.type } },
        )
        uploadedImagePreset.value = uploaded.imagePreset
      }
      imagePreset = uploadedImagePreset.value
    }

    if (imageMode.value === 'upload' || isRoomSetupRetry) {
      await api.request(`/api/rooms/${encodeURIComponent(code)}/puzzle/settings`, {
        method: 'PUT',
        body: {
          geometry: geometryNames[geometry.value],
          pieceCount: pieces.value,
          showPlacementGuides: showGuides.value,
          imagePreset,
        },
      })
    }

    await navigateTo(roomPath(code))
  } catch (error) {
    console.error('Failed to create room with selected puzzle settings', error)
    createError.value = createdRoomCode.value ? t('create.uploadFailed') : t('create.serverError')
  } finally {
    isCreating.value = false
  }
}

</script>

<style scoped>
.create-page { padding-top: 32px; padding-bottom: 40px; }
.back-link { color: var(--muted); font-size: 13px; }
.back-link:hover { color: var(--green); }
.page-intro { margin: 28px 0 24px; }
.create-layout { display: grid; grid-template-columns: minmax(0, 1fr) 372px; align-items: start; gap: 28px; }
.create-form { display: grid; gap: 18px; }
.form-section { padding: 24px; }
.form-control.invalid { border-color: var(--red); }
.section-note { margin: 6px 0 18px; color: var(--muted); font-size: 13px; }
.form-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 18px; }
.choice-fieldset { min-width: 0; margin: 22px 0 0; padding: 0; border: 0; }
.choice-fieldset legend { padding: 0; }
.choice-grid { display: grid; gap: 9px; }
.choice-grid.two { grid-template-columns: repeat(2, 1fr); }
.choice-button { min-height: 48px; display: flex; align-items: center; justify-content: center; gap: 7px; padding: 8px 10px; border: 1px solid var(--line); border-radius: 11px; background: var(--surface); font-size: 13px; cursor: pointer; }
.choice-button:hover { border-color: #afc1b2; }
.choice-button.selected { border: 1.5px solid var(--green); background: var(--green-soft); color: var(--green); font-weight: 700; }
.puzzle-options { padding-top: 25px; }
.image-tab-row { display: flex; gap: 22px; margin-bottom: 14px; border-bottom: 1px solid var(--line); }
.text-tab { padding: 5px 0 12px; border: 0; border-bottom: 2px solid transparent; background: transparent; color: var(--muted); font-size: 13px; cursor: pointer; }
.text-tab.active { border-color: var(--green); color: var(--green); font-weight: 700; }
.scene-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 13px; }
.scene-option { min-width: 0; padding: 0; border: 0; background: transparent; text-align: left; color: var(--muted); font-size: 12px; cursor: pointer; }
.scene-option .puzzle-art { margin-bottom: 8px; border: 2px solid transparent; border-radius: 10px; }
.scene-option.selected .puzzle-art { border-color: var(--green); }
.scene-option.selected { color: var(--green); font-weight: 700; }
.upload-box { min-height: 190px; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 10px; padding: 24px; border: 1px dashed #c9c9be; border-radius: 15px; background: #f6f5ef; text-align: center; }
.upload-box.dragging { border-color: var(--green); background: var(--green-soft); }
.upload-icon { color: var(--green); font-size: 32px; }
.upload-box .form-help { margin: 0; }
.geometries { grid-template-columns: repeat(3, minmax(0, 1fr)); }
.counts { grid-template-columns: repeat(4, minmax(0, 1fr)); }
.counts .choice-button { padding-inline: 6px; }
.toggle-row { display: flex; align-items: center; justify-content: space-between; gap: 16px; margin-top: 20px; padding-top: 17px; border-top: 1px solid var(--line); font-size: 13px; }
.toggle-row .form-help { margin-top: 5px; }
.toggle { width: 48px; height: 28px; flex: none; display: flex; align-items: center; padding: 3px; border: 0; border-radius: 99px; background: #a4aaa2; cursor: pointer; }
.toggle span { width: 22px; height: 22px; border-radius: 50%; background: white; transition: transform .2s; }
.toggle.on { background: var(--green); }
.toggle.on span { transform: translateX(20px); }
.summary-card { position: sticky; top: 20px; padding: 24px; }
.summary-card .puzzle-art { margin: 18px 0; }
.summary-card h3 { margin: 0; font-size: 18px; }
.summary-scene, .summary-details { color: var(--muted); font-size: 13px; }
.summary-scene { margin: 7px 0 12px; }
.summary-details { display: grid; gap: 4px; }
.summary-card hr { margin: 17px 0; border: 0; border-top: 1px solid var(--line); }
.summary-copy { margin: 0 0 16px; color: var(--muted); font-size: 13px; line-height: 1.5; }
.prototype-note { margin: 11px 0 0; color: var(--muted); text-align: center; font-size: 11px; line-height: 1.4; }
.created-room-link { display: block; margin-top: 10px; color: var(--green); text-align: center; font-size: 12px; font-weight: 650; }
.sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0,0,0,0); white-space: nowrap; }
@media (max-width: 900px) { .create-layout { grid-template-columns: minmax(0, 1fr) 310px; gap: 18px; } .form-section, .summary-card { padding: 19px; } }
@media (max-width: 700px) { .create-page { padding-top: 24px; } .create-layout { grid-template-columns: 1fr; } .summary-card { position: static; grid-row: 1; } .form-grid { grid-template-columns: 1fr; gap: 14px; } .create-form { grid-row: 2; } }
@media (max-width: 420px) { .choice-grid.two { grid-template-columns: 1fr; } .geometries { grid-template-columns: repeat(2, 1fr); } .counts { grid-template-columns: repeat(2, 1fr); } .scene-grid { gap: 8px; } .form-section, .summary-card { padding: 16px; } }
</style>
