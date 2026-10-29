<template>
  <div class="room-app" :style="viewportStyle">
    <SiteHeader :room-code="code" @more="activePanel = 'details'" />

    <main v-if="requiresJoin" class="room-entry page-shell">
      <section class="card room-entry-card">
        <p class="eyebrow">{{ t('room.guestEntry') }}</p>
        <h1>{{ t('room.joinTitle') }}</h1>
        <p class="muted">{{ t('room.joinDescription') }}</p>
        <p v-if="joinApprovalPending" class="approval-status">{{ t('room.rejoinPending') }}</p>
        <p v-else-if="joinApprovalRejected" class="form-error" role="status">{{ t('room.rejoinRejected') }}</p>
        <template v-if="!joinApprovalPending">
          <label class="form-label" for="room-guest-name">{{ t('home.nickname') }}</label>
          <input id="room-guest-name" v-model="joinName" class="form-control" maxlength="24" autocomplete="nickname">
        </template>
        <p v-if="entryError" class="form-error" role="alert">{{ entryError }}</p>
        <button v-if="!joinApprovalPending" class="btn btn-primary btn-block" :disabled="isJoining || !joinName.trim()" @click="joinRoom">{{ isJoining ? '…' : joinApprovalRejected ? t('room.requestRejoinAgain') : t('join.joinButton') }}</button>
      </section>
    </main>

    <main v-else-if="!roomState || !puzzleState" class="room-entry page-shell">
      <section class="card room-entry-card"><p class="eyebrow">{{ t('room.syncing') }}</p><h1>{{ t('room.loadingTitle') }}</h1><p class="muted">{{ connectionError || t('room.loadingDescription') }}</p><button v-if="connectionState === 'offline'" class="btn btn-primary btn-block" @click="retryConnection">{{ t('room.retryButton') }}</button></section>
    </main>

    <main v-else-if="isComplete" class="completion-page page-shell-wide">
      <div class="completion-sync">✓　{{ t('room.prototypeStatus') }}</div>
      <p class="eyebrow">✓　{{ t('room.completeEyebrow') }}</p>
      <h1 class="serif-title">{{ t('room.completeTitle') }}</h1>
      <p class="page-description">{{ roomName }} · {{ t('room.completeSummary', { pieces: totalPieces }) }}</p>
      <div class="completion-layout">
        <div class="completion-art card-muted"><PuzzleArtwork :scene="'forest'" :image-src="puzzleImageSource" :alt="sceneLabel" /><p>{{ sceneLabel }} · {{ geometryLabel }} · {{ totalPieces }} / {{ totalPieces }} {{ t('shared.pieces') }}</p></div>
        <aside class="card completion-card"><h2>{{ t('room.completeTogether') }}</h2><div class="completion-progress"><span>{{ totalPieces }} / {{ totalPieces }} {{ t('shared.pieces') }}</span><strong>%100</strong></div><div class="progress-track"><span style="width:100%" /></div><RoomPlayerList :players="players" :t="t" /><p class="muted">{{ t('room.completeRoomOpen') }}</p><button class="btn btn-block" @click="dismissedComplete = true">◉　{{ t('room.backToRoom') }}</button><button v-if="canManageRoom" class="btn btn-primary btn-block" :disabled="connectionState !== 'current'" @click="startNextPuzzle">↻　{{ t('room.startNextPuzzle') }}</button><button class="btn btn-block" @click="navigateTo(localePath('create-room'))">＋　{{ t('room.newRoom') }}</button></aside>
      </div>
    </main>

    <main v-else class="room-page page-shell-wide">
      <div class="room-heading">
        <div><h1>{{ roomName }}</h1><p>{{ sceneLabel }} · {{ geometryLabel }} · {{ totalPieces }} {{ t('shared.pieces') }}</p></div>
        <div class="room-progress-summary"><button class="sync-badge" :class="connectionState" type="button" @click="retryConnection">{{ connectionLabel }}</button><div class="progress-info"><strong>{{ placedPieces }} / {{ totalPieces }} {{ t('shared.pieces') }}</strong><span>%{{ progress }}</span><div class="progress-track"><span :style="{ width: `${progress}%` }" /></div></div></div>
      </div>
      <p v-if="connectionError" class="prototype-banner" role="status">{{ connectionError }}</p>

      <div class="room-main">
        <section class="room-workspace">
          <div class="board-card card-muted">
            <div class="board-toolbar"><span>▦　{{ roomState.showPlacementGuides ? t('room.guidesOpen') : t('room.guidesOff') }}</span><div class="board-toolbar-actions"><button v-if="canManageRoom" type="button" @click="openRules">⚙　{{ t('room.gameRules') }}</button><button v-if="canManageRoom" type="button" @click="togglePieceTray">{{ roomState.isPieceTrayOpen ? t('room.hideTray') : t('room.showTray') }}</button><button class="view-reference-button" type="button" @click="showReference = !showReference"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7-10-7-10-7Z"/><circle cx="12" cy="12" r="3"/></svg><span>{{ showReference ? t('room.hideReference') : t('room.viewReference') }}</span></button><button class="expand-button" type="button" :aria-label="isFullscreen ? t('room.exitFullscreen') : t('room.fullscreen')" :title="isFullscreen ? t('room.exitFullscreen') : t('room.fullscreen')" @click="toggleFullscreen"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M8 3H5a2 2 0 0 0-2 2v3m13-5h3a2 2 0 0 1 2 2v3M3 16v3a2 2 0 0 0 2 2h3m8 0h3a2 2 0 0 0 2-2v-3"/></svg></button></div></div>
            <div class="board-frame" :class="{ 'board-expanded': isExpanded }" ref="boardFrame">
              <PuzzleBoardCanvas :expanded="isFullscreen" :snapshot="puzzleState" :scene="puzzleImageSource" :guides="roomState.showPlacementGuides" :show-reference="showReference" :tray-open="roomState.isPieceTrayOpen" :zoom="zoom" :remote-drags="remoteDrags" :begin-drag="beginPieceDrag" :update-drag="updatePieceDrag" :end-drag="endPieceDrag" :alt="t('room.puzzleBoardAlt')" :reference-alt="t('room.referenceImage')" :image-load-error-label="t('room.imageLoadError')" :retry-image-label="t('room.retryImage')" :move-rejected-label="t('room.moveRejected')" :close-reference-label="t('shared.close')" @close-reference="showReference = false" @error="connectionError = $event" />
              <button v-if="isFullscreen" class="fullscreen-exit" type="button" :aria-label="t('room.exitFullscreen')" :title="t('room.exitFullscreen')" @click="toggleFullscreen"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="m6 6 12 12M18 6 6 18"/></svg></button>
            </div>
            <div class="board-footer"><div class="zoom-control"><button type="button" :aria-label="t('room.zoomOut')" :disabled="zoom <= (roomState.isPieceTrayOpen ? 100 : 60)" @click="zoom = Math.max(roomState.isPieceTrayOpen ? 100 : 60, zoom - 10)">−</button><span class="zoom-value">%{{ zoom }}</span><button type="button" :aria-label="t('room.zoomIn')" :disabled="zoom >= 160" @click="zoom = Math.min(160, zoom + 10)">＋</button><button class="fullscreen-control" type="button" :aria-label="isFullscreen ? t('room.exitFullscreen') : t('room.fullscreen')" :title="isFullscreen ? t('room.exitFullscreen') : t('room.fullscreen')" @click="toggleFullscreen"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M8 3H5a2 2 0 0 0-2 2v3m13-5h3a2 2 0 0 1 2 2v3M3 16v3a2 2 0 0 0 2 2h3m8 0h3a2 2 0 0 0 2-2v-3"/></svg></button></div></div>
          </div>
        </section>

        <aside class="room-sidebar card">
          <section class="sidebar-section players-section">
            <div class="sidebar-heading">
              <h2><button class="sidebar-collapse-toggle" type="button" aria-controls="sidebar-players-content" :aria-expanded="!playersCollapsed" @click="playersCollapsed = !playersCollapsed"><span>{{ t('room.players', { count: players.length }) }}</span><span class="collapse-chevron" aria-hidden="true">{{ playersCollapsed ? '⌄' : '⌃' }}</span></button></h2>
              <button :aria-label="t('room.roomDetails')" @click="activePanel = 'details'">ⓘ</button>
            </div>
            <div v-if="!playersCollapsed" id="sidebar-players-content" class="collapsible-section-content">
              <RoomPlayerList :players="players" :t="t" :can-moderate="canManageRoom" @approve-voice="approveVoice" @reject-voice="rejectVoice" @kick-voice="kickFromVoice" @kick-member="kickMember" />
              <div v-if="canManageRoom && roomState.pendingRoomRejoins?.length" class="rejoin-requests">
                <p>{{ t('room.rejoinRequests') }}</p>
                <div v-for="request in roomState.pendingRoomRejoins ?? []" :key="request.memberId" class="rejoin-request">
                  <strong>{{ request.displayName }}</strong>
                  <button type="button" @click="approveRejoin(request.memberId)">{{ t('room.approveJoin') }}</button>
                  <button type="button" @click="rejectRejoin(request.memberId)">{{ t('room.rejectJoin') }}</button>
                </div>
              </div>
              <button class="btn btn-block" @click="copyInvite">♧　{{ copied ? t('room.copied') : t('room.inviteFriends') }}</button>
              <div class="room-code-row"><span>{{ t('room.privateCode', { code }) }}</span><button type="button" @click="copyInvite" :aria-label="copied ? t('room.copied') : t('room.copyInvite')" :title="copied ? t('room.copied') : t('room.copyInvite')"><svg v-if="!copied" viewBox="0 0 24 24" aria-hidden="true"><rect x="8" y="8" width="12" height="13" rx="2"/><path d="M16 8V5a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v10a2 2 0 0 0 2 2h3"/></svg><svg v-else viewBox="0 0 24 24" aria-hidden="true"><path d="m5 12 4 4L19 6"/></svg></button></div>
              <p v-if="copyError" class="form-error copy-error" role="alert">{{ copyError }}</p>
            </div>
          </section>
          <section class="sidebar-section voice-section">
            <div class="voice-section-heading">
              <h2><button class="sidebar-collapse-toggle" type="button" aria-controls="sidebar-voice-content" :aria-expanded="!voiceCollapsed" @click="voiceCollapsed = !voiceCollapsed"><span>♧　{{ t('room.voiceTitle', { count: voiceCount }) }}<small v-if="pendingVoiceCount"> · {{ pendingVoiceCount }} {{ t('room.voiceRequestsShort') }}</small></span><span class="collapse-chevron" aria-hidden="true">{{ voiceCollapsed ? '⌄' : '⌃' }}</span></button></h2>
              <RoomVoiceControls v-if="isVoiceApproved && voiceCollapsed" compact :microphone-enabled="microphoneEnabled" :microphone-pending="microphonePending" :speaker-enabled="speakerEnabled" :error="voiceError" :t="t" @toggle-microphone="toggleMicrophone" @toggle-speaker="toggleSpeaker" />
            </div>
            <div v-if="!voiceCollapsed" id="sidebar-voice-content" class="collapsible-section-content">
              <p>{{ isVoiceApproved ? t(microphoneEnabled ? 'room.voiceJoinedMicOn' : 'room.voiceJoinedMicOff') : ownVoiceStatus === 'PendingApproval' ? t('room.voiceApprovalPending') : t('room.voiceDescription') }}</p>
              <RoomVoiceControls v-if="isVoiceApproved" :microphone-enabled="microphoneEnabled" :microphone-pending="microphonePending" :speaker-enabled="speakerEnabled" :audio-inputs="audioInputDevices" :selected-audio-input-id="selectedAudioInputId" :participants="voiceParticipants" :error="voiceError" :t="t" @toggle-microphone="toggleMicrophone" @toggle-speaker="toggleSpeaker" @leave-voice="leaveVoice" @select-audio-input="selectAudioInput" @set-participant-volume="setParticipantVolume" @toggle-participant-mute="toggleParticipantMute" />
              <p v-else-if="voiceError" class="form-error" role="alert">{{ voiceError }}</p>
              <div v-if="canManageRoom" class="voice-approval-requests">
                <div v-for="player in players.filter(item => item.voiceStatus === 'PendingApproval')" :key="player.id" class="voice-approval-row">
                  <strong>{{ player.name }}</strong>
                  <button type="button" :aria-label="t('room.approveVoice')" :title="t('room.approveVoice')" @click="approveVoice(player.id)">✓</button>
                  <button type="button" :aria-label="t('room.rejectVoice')" :title="t('room.rejectVoice')" @click="rejectVoice(player.id)">×</button>
                </div>
              </div>
              <button v-if="!isVoiceApproved" class="btn btn-block" :disabled="ownVoiceStatus === 'PendingApproval' || connectionState !== 'current'" @click="requestVoiceJoin()">♧　{{ ownVoiceStatus === 'PendingApproval' ? t('room.voiceApprovalPending') : t('room.joinVoice') }}</button>
            </div>
          </section>
          <section class="sidebar-section chat-section">
            <div class="sidebar-heading"><h2>{{ t('room.chat') }}</h2><span>{{ t('room.chatPlayerCount', { count: players.length }) }}</span></div>
            <div ref="desktopChatList" class="chat-list" aria-live="polite" aria-relevant="additions text">
              <p v-if="!messages.length" class="chat-empty">{{ t('room.chatEmpty') }}</p>
              <article v-for="message in messages" :key="message.id" class="chat-message" :class="{ own: message.own }"><div><strong>{{ message.name }}<span v-if="message.own"> · {{ t('room.you') }}</span></strong><time>{{ message.time }}</time></div><p>{{ message.text }}</p></article>
            </div>
            <p v-if="chatError" class="form-error chat-error" role="alert">{{ chatError }}</p>
            <form class="chat-form" @submit.prevent="sendMessage"><input v-model="chatDraft" maxlength="500" :placeholder="t('room.messagePlaceholder')" :aria-label="t('room.messagePlaceholder')"><button type="submit" :aria-label="t('room.send')" :disabled="isSendingMessage || connectionState !== 'current' || !chatDraft.trim()">➤</button></form>
            <button class="report-link" @click="openReport">⚐　{{ t('room.report') }}</button>
          </section>
        </aside>
      </div>

      <nav class="mobile-room-nav" :aria-label="t('room.roomActions')">
        <button @click="activePanel = 'chat'">◯<span>{{ t('room.chat') }}</span></button>
        <button @click="activePanel = 'voice'">♧<span>{{ t('room.voiceNav', { status: isVoiceApproved ? t('room.voiceOn') : t('room.voiceOff') }) }}</span></button>
        <button @click="activePanel = 'details'">♙<span>{{ t('room.roomNav', { count: players.length, capacity: roomState.capacity }) }}</span></button>
      </nav>
    </main>

    <div v-if="activePanel" class="modal-backdrop" @click.self="closePanel">
      <section v-if="activePanel === 'chat'" class="room-drawer chat-drawer" role="dialog" :aria-label="t('room.chat')" aria-modal="true">
        <div class="drawer-grabber"/><div class="drawer-header"><h2>{{ t('room.chat') }}</h2><button @click="closePanel">×</button></div>
        <div class="voice-status" :class="{ active: isVoiceApproved }"><span>♩　{{ t('room.voiceStatus', { status: isVoiceApproved ? t('room.voiceOn') : t('room.voiceOff') }) }}</span><small>{{ isVoiceApproved ? t(microphoneEnabled ? 'room.voiceJoinedMicOn' : 'room.voiceJoinedMicOff') : t('room.voicePrivateNote') }}</small></div>
        <button class="btn btn-block" @click="activePanel = 'voice'">{{ t('room.voiceTitle', { count: voiceCount }) }}</button>
        <div ref="mobileChatList" class="drawer-chat-list" aria-live="polite" aria-relevant="additions text"><p v-if="!messages.length" class="chat-empty">{{ t('room.chatEmpty') }}</p><article v-for="message in messages" :key="`drawer-${message.id}`" class="chat-message" :class="{ own: message.own }"><div><strong>{{ message.name }}<span v-if="message.own"> · {{ t('room.you') }}</span></strong><time>{{ message.time }}</time></div><p>{{ message.text }}</p></article></div>
        <p v-if="chatError" class="form-error chat-error" role="alert">{{ chatError }}</p>
        <form class="chat-form" @submit.prevent="sendMessage"><input v-model="chatDraft" maxlength="500" :placeholder="t('room.messagePlaceholder')" :aria-label="t('room.messagePlaceholder')"><button type="submit" :aria-label="t('room.send')" :disabled="isSendingMessage || connectionState !== 'current' || !chatDraft.trim()">➤</button></form>
      </section>

      <section v-else-if="activePanel === 'details'" class="room-drawer details-drawer" role="dialog" :aria-label="t('room.roomDetails')" aria-modal="true">
        <div class="drawer-grabber"/><div class="drawer-header"><h2>{{ t('room.roomDetails') }}</h2><button @click="closePanel">×</button></div>
        <h3>{{ roomName }}</h3><p class="muted">{{ roomState.visibility === 'Private' ? t('create.private') : t('create.public') }} · {{ code }} · {{ sceneLabel }} · {{ totalPieces }} {{ t('shared.pieces') }}</p>
        <button class="btn btn-block" @click="copyInvite">♧　{{ copied ? t('room.copied') : t('room.copyInvite') }}</button>
        <RoomPlayerList :players="players" :t="t" :can-moderate="canManageRoom" @approve-voice="approveVoice" @reject-voice="rejectVoice" @kick-voice="kickFromVoice" @kick-member="kickMember" />
        <div class="drawer-voice"><h3>{{ t('room.voiceStatus', { status: isVoiceApproved ? t('room.voiceOn') : t('room.voiceOff') }) }}</h3><p class="muted">{{ ownVoiceStatus === 'PendingApproval' ? t('room.voiceApprovalPending') : t('room.voiceDescription') }}</p><button class="btn btn-block" @click="activePanel = 'voice'">{{ t('room.voiceTitle', { count: voiceCount }) }}</button></div>
        <div class="drawer-bottom-actions"><button @click="openReport">⚐　{{ t('room.report') }}</button><NuxtLink :to="localePath('/')">{{ t('room.leaveRoom') }}</NuxtLink></div>
      </section>

      <section v-else-if="activePanel === 'voice'" class="room-drawer details-drawer" role="dialog" :aria-label="t('room.voiceTitle', { count: voiceCount })" aria-modal="true">
        <div class="drawer-grabber"/><div class="drawer-header"><h2>{{ t('room.voiceTitle', { count: voiceCount }) }}</h2><button @click="closePanel">×</button></div>
        <div class="voice-status" :class="{ active: isVoiceApproved }"><span>♩　{{ t('room.voiceStatus', { status: isVoiceApproved ? t('room.voiceOn') : t('room.voiceOff') }) }}</span><small>{{ isVoiceApproved ? t(microphoneEnabled ? 'room.voiceJoinedMicOn' : 'room.voiceJoinedMicOff') : t('room.voicePrivateNote') }}</small></div>
        <RoomPlayerList :players="players" :t="t" :can-moderate="canManageRoom" @approve-voice="approveVoice" @reject-voice="rejectVoice" @kick-voice="kickFromVoice" @kick-member="kickMember" />
        <RoomVoiceControls v-if="isVoiceApproved" :microphone-enabled="microphoneEnabled" :microphone-pending="microphonePending" :speaker-enabled="speakerEnabled" :audio-inputs="audioInputDevices" :selected-audio-input-id="selectedAudioInputId" :participants="voiceParticipants" :error="voiceError" :t="t" @toggle-microphone="toggleMicrophone" @toggle-speaker="toggleSpeaker" @leave-voice="leaveVoice" @select-audio-input="selectAudioInput" @set-participant-volume="setParticipantVolume" @toggle-participant-mute="toggleParticipantMute" />
        <button v-if="!isVoiceApproved" class="btn btn-block" :disabled="ownVoiceStatus === 'PendingApproval'" @click="requestVoiceJoin">{{ ownVoiceStatus === 'PendingApproval' ? t('room.voiceApprovalPending') : t('room.joinVoice') }}</button>
      </section>

      <section v-else-if="activePanel === 'rules'" class="room-drawer rules-drawer" role="dialog" :aria-label="t('room.gameRules')" aria-modal="true">
        <div class="drawer-grabber"/><div class="drawer-header"><div><h2>{{ t('room.gameRules') }}</h2><p class="muted">{{ t('room.nextPuzzleRules') }}</p></div><button :aria-label="t('shared.close')" @click="closePanel">×</button></div>
        <form class="rules-form" :inert="isSavingRules" :aria-busy="isSavingRules" @submit.prevent="saveNextPuzzleSettings">
          <label class="form-label" for="next-geometry">{{ t('create.geometry') }}</label>
          <select id="next-geometry" v-model="nextPuzzleGeometry" class="form-control"><option v-for="option in geometryOptions" :key="option.id" :value="option.id">{{ t(option.label) }}</option></select>
          <label class="form-label" for="next-piece-count">{{ t('create.pieceCount') }}</label>
          <select id="next-piece-count" v-model.number="nextPuzzlePieceCount" class="form-control"><option v-for="count in [48, 96, 192, 384]" :key="count" :value="count">{{ count }} {{ t('shared.pieces') }}</option></select>
          <label class="form-label" for="next-image">{{ t('room.puzzleImage') }}</label>
          <select id="next-image" v-model="nextPuzzleImagePreset" class="form-control"><option v-for="option in sceneOptions" :key="option.id" :value="option.id">{{ t(option.label) }}</option><option v-if="nextPuzzleImagePreset.startsWith('upload-') || nextPuzzleImagePreset === 'custom-pending'" :value="nextPuzzleImagePreset">{{ t('room.customImage') }}</option></select>
          <div class="custom-image-control" :class="{ dragging: isNextImageDragging, 'has-preview': nextPuzzleImagePreviewUrl && (nextPuzzleImagePreset.startsWith('upload-') || nextPuzzleImagePreset === 'custom-pending') }" @dragover.prevent="isNextImageDragging = true" @dragleave.prevent="isNextImageDragging = false" @drop.prevent="dropNextPuzzleImage">
            <input ref="nextImageInput" class="sr-only" type="file" accept="image/jpeg,image/png,image/webp" @change="selectNextPuzzleImage">
            <img v-if="nextPuzzleImagePreviewUrl && (nextPuzzleImagePreset.startsWith('upload-') || nextPuzzleImagePreset === 'custom-pending')" class="custom-image-preview" :src="nextPuzzleImagePreviewUrl" :alt="t('room.customImage')">
            <div><strong>{{ nextPuzzleImageFile?.name || (nextPuzzleImagePreset.startsWith('upload-') ? t('room.customImage') : t('room.customImageHelp')) }}</strong><small>{{ t('room.customImageRules') }}</small></div>
            <button class="btn" type="button" :disabled="isSavingRules" @click="nextImageInput?.click()">{{ nextPuzzleImagePreset.startsWith('upload-') || nextPuzzleImageFile ? t('room.replaceCustomImage') : t('room.chooseCustomImage') }}</button>
          </div>
          <div class="rules-toggle-row"><div><strong>{{ t('create.guides') }}</strong><small>{{ t('create.guidesHelp') }}</small></div><button type="button" role="switch" :aria-label="t('create.guides')" :aria-checked="nextPuzzleShowGuides" class="toggle" :class="{ on: nextPuzzleShowGuides }" @click="nextPuzzleShowGuides = !nextPuzzleShowGuides"><span /></button></div>
          <p v-if="rulesSaved" class="success-note" role="status">{{ t('room.nextRulesSaved') }}</p>
          <p v-if="rulesError" class="form-error" role="alert">{{ rulesError }}</p>
          <button class="btn btn-primary btn-block" type="submit" :disabled="isSavingRules || connectionState !== 'current'">{{ isSavingRules ? '…' : t('room.saveRules') }}</button>
          <p class="start-now-warning">{{ t('room.startNowWarning') }}</p>
          <div v-if="isStartPuzzleConfirmationOpen" class="start-puzzle-confirmation" role="group" aria-labelledby="start-puzzle-confirmation-text">
            <p id="start-puzzle-confirmation-text">{{ t('room.startNowConfirm') }}</p>
            <button class="btn btn-primary btn-block" type="button" :disabled="isSavingRules || connectionState !== 'current'" @click="startPuzzleNow">{{ isSavingRules ? '…' : t('room.startPuzzleNow') }}</button>
            <button class="btn btn-block" type="button" @click="isStartPuzzleConfirmationOpen = false">{{ t('room.keepCurrentPuzzle') }}</button>
          </div>
          <button v-else class="btn btn-block start-now-button" type="button" :disabled="isSavingRules || connectionState !== 'current'" @click="isStartPuzzleConfirmationOpen = true">{{ t('room.startPuzzleNow') }}</button>
          <button class="btn btn-quiet btn-block" type="button" @click="closePanel">{{ t('report.cancel') }}</button>
        </form>
      </section>

      <section v-else-if="activePanel === 'report'" class="report-modal card" role="dialog" :aria-label="t('room.report')" aria-modal="true">
        <button class="report-close" :aria-label="t('shared.close')" @click="closePanel">×</button>
        <template v-if="reportStep === 1">
          <h2>{{ t('report.title') }}</h2><p>{{ t('report.description') }}</p>
          <fieldset><legend>{{ t('report.category') }}</legend><button v-for="item in reportCategories" :key="item.id" class="report-option" :class="{ selected: reportCategory === item.id }" @click="reportCategory = item.id">{{ reportCategory === item.id ? '◉' : '○' }}　{{ t(item.label) }}</button></fieldset>
          <label class="form-label" for="reported-player">{{ t('report.player') }}</label><select id="reported-player" class="form-control" v-model="reportedPlayer"><option v-for="player in players.filter(item => !item.own)" :key="player.id" :value="player.name">{{ player.name }}</option></select>
          <p class="form-help">{{ t('report.roomIncluded', { roomName, code }) }}</p><button class="btn btn-primary btn-block" :disabled="!reportCategory" @click="reportStep = 2">→　{{ t('report.continue') }}</button><button class="btn btn-quiet btn-block" @click="closePanel">{{ t('report.cancel') }}</button>
        </template>
        <template v-else-if="reportStep === 2">
          <h2>{{ t('report.reasonTitle') }}</h2><p>{{ t('report.reasonDescription', { player: reportedPlayer, roomName }) }}</p>
          <div class="report-reasons"><button v-for="reason in reportReasons" :key="reason" class="report-option" :class="{ selected: reportReason === reason }" @click="reportReason = reason">{{ reportReason === reason ? '◉' : '○' }}　{{ t(reason) }}</button></div>
          <label class="form-label" for="report-note">{{ t('report.noteLabel') }}</label><textarea id="report-note" v-model="reportNote" class="report-textarea" maxlength="400" :placeholder="t('report.notePlaceholder')" />
          <button class="btn btn-primary btn-block" :disabled="!reportReason" @click="submitReport">➤　{{ t('report.send') }}</button><button class="btn btn-quiet btn-block" @click="reportStep = 1">←　{{ t('report.back') }}</button>
        </template>
        <template v-else>
          <div class="report-success">✓</div><h2>{{ t('report.received') }}</h2><p>{{ t('report.receivedDescription') }}</p><div class="report-summary"><strong>{{ t(reportCategory) }} · {{ reportedPlayer }}</strong><span>{{ t(reportReason) }}</span><span>{{ roomName }} · {{ code }}</span></div><p>{{ t('report.resumeNote') }}</p><button class="btn btn-primary btn-block" @click="closePanel">{{ t('report.return') }}</button>
        </template>
      </section>
    </div>

    <div v-if="connectionState !== 'current'" class="connection-banner" role="status">
      <strong>{{ connectionTitle }}</strong><span>{{ connectionDescription }}</span>
      <button class="btn btn-primary" :disabled="connectionState === 'reconnecting'" @click="retryConnection">{{ connectionState === 'syncing' ? t('room.syncingButton') : t('room.retryButton') }}</button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { createSocialPreviewMeta, socialLocales } from '~~/shared/social-preview'
import type { HubConnection } from '@microsoft/signalr'
import type { PuzzleDrop, PuzzleGeometry, PuzzlePiece, PuzzleSnapshot, RoomChatMessageSnapshot, RoomMemberResult, RoomSnapshot } from '~/types/puzzle'

type Player = { id: string; name: string; initial: string; color: string; own?: boolean; isConnected: boolean; voiceStatus: 'NotRequested' | 'PendingApproval' | 'Approved' }
type ChatMessage = { id: string; name: string; time: string; text: string; own: boolean; createdAtUtc: string }
type VoiceSignalType = 'offer' | 'answer' | 'ice' | 'renegotiate'
type VoicePeer = { connection: RTCPeerConnection; audio: HTMLAudioElement; pendingIce: RTCIceCandidateInit[]; generation: string; isOfferer: boolean; pendingRenegotiation: boolean; offerRetryTimer?: ReturnType<typeof setTimeout>; offerAttempts: number }
type AudioInputOption = { deviceId: string; label: string }

definePageMeta({
  i18n: false,
  alias: ['/oda/:code', '/sala/:code'],
})

const route = useRoute()
const { locale, loadLocaleMessages, setLocaleCookie, t } = useI18n()
const localePath = useLocalePath()
const api = useMoveAndMuteApi()
const { isValidPuzzleImage, preparePuzzleImage } = usePuzzleImageUpload()
const guestPreferences = useGuestPreferences()
const { nickname: guestNickname } = guestPreferences
const code = computed(() => String(route.params.code ?? '').toUpperCase())
const roomState = shallowRef<RoomSnapshot | null>(null)
const puzzleState = shallowRef<PuzzleSnapshot | null>(null)
const memberId = ref<string | null>(null)
const connection = shallowRef<HubConnection>()
const remoteDrags = ref<Record<number, { x: number; y: number; isOnBoard: boolean; sequence: number }>>({})
const requiresJoin = ref(false)
const joinName = ref('')
const isJoining = ref(false)
const entryError = ref('')
const joinApprovalPending = ref(false)
const joinApprovalRejected = ref(false)
let rejoinPollTimer: ReturnType<typeof setTimeout> | undefined
const connectionError = ref('')
const dismissedComplete = ref(false)
const roomName = computed(() => roomState.value?.name ?? t('room.sampleName'))
const totalPieces = computed(() => puzzleState.value?.pieceCount ?? roomState.value?.pieceCount ?? 96)
const placedPieces = computed(() => puzzleState.value?.placedCount ?? 0)
const progress = computed(() => Math.round(placedPieces.value / Math.max(1, totalPieces.value) * 100))
const isComplete = computed(() => !dismissedComplete.value && puzzleState.value?.completedAtUtc != null)
const canManageRoom = computed(() => roomState.value?.members.some(member =>
  member.id === memberId.value && member.isOwner && member.isConnected) ?? false)
const players = computed<Player[]>(() => (roomState.value?.members ?? []).map((member, index) => ({
  id: member.id,
  name: member.displayName,
  initial: member.displayName.slice(0, 1).toUpperCase(),
  color: ['green', 'purple', 'gold'][index % 3]!,
  own: member.id === memberId.value,
  isConnected: member.isConnected,
  voiceStatus: member.voiceStatus,
})))
const ownMember = computed(() => roomState.value?.members.find(member => member.id === memberId.value))
const ownVoiceStatus = computed(() => ownMember.value?.voiceStatus ?? 'NotRequested')
const isVoiceApproved = computed(() => ownVoiceStatus.value === 'Approved')
const voiceCount = computed(() => roomState.value?.members.filter(member => member.isConnected && member.voiceStatus === 'Approved').length ?? 0)
const pendingVoiceCount = computed(() => roomState.value?.members.filter(member => member.voiceStatus === 'PendingApproval').length ?? 0)
const voiceParticipants = computed(() => players.value
  .filter(player => !player.own && player.isConnected && player.voiceStatus === 'Approved')
  .map(player => ({
    id: player.id,
    name: player.name,
    volume: peerVolumes.value[player.id] ?? 100,
    muted: mutedPeerIds.value[player.id] ?? false,
    connectionState: voicePeerStates.value[player.id] ?? 'Connecting',
    audioReceiving: voiceAudioReceived.value[player.id] ?? false,
  })))
const geometryKeys: Record<string, string> = {
  ClassicJigsaw: 'geometry.classic', Triangles: 'geometry.triangles', Quadrilaterals: 'geometry.quadrilaterals',
  Pentagons: 'geometry.pentagons', Hexagons: 'geometry.hexagons', ShatteredGlass: 'geometry.shattered',
}
const geometryLabel = computed(() => t(geometryKeys[roomState.value?.geometry ?? 'ClassicJigsaw'] ?? 'geometry.classic'))
const sceneKeys: Record<string, string> = { forest: 'scenes.lake', coast: 'scenes.coast', garden: 'scenes.garden' }
const sceneLabel = computed(() => {
  const preset = roomState.value?.imagePreset ?? 'forest'
  return preset.startsWith('upload-') ? t('room.customImage') : t(sceneKeys[preset] ?? 'scenes.lake')
})
const puzzleImageSource = computed(() => {
  const preset = roomState.value?.imagePreset ?? 'forest'
  return preset.startsWith('upload-') ? `${api.base}/api/rooms/${encodeURIComponent(code.value)}/images/${preset}` : preset
})
const geometryOptions: Array<{ id: PuzzleGeometry; label: string }> = [
  { id: 'ClassicJigsaw', label: 'geometry.classic' }, { id: 'Triangles', label: 'geometry.triangles' },
  { id: 'Quadrilaterals', label: 'geometry.quadrilaterals' }, { id: 'Pentagons', label: 'geometry.pentagons' },
  { id: 'Hexagons', label: 'geometry.hexagons' }, { id: 'ShatteredGlass', label: 'geometry.shattered' },
]
const sceneOptions = [
  { id: 'forest', label: 'scenes.lake' }, { id: 'coast', label: 'scenes.coast' }, { id: 'garden', label: 'scenes.garden' },
]
const messages = ref<ChatMessage[]>([])
const desktopChatList = ref<HTMLElement | null>(null)
const mobileChatList = ref<HTMLElement | null>(null)
const chatDraft = ref('')
const chatError = ref('')
const isSendingMessage = ref(false)
const copied = ref(false)
const copyError = ref('')
const microphoneEnabled = ref(false)
const microphonePending = ref(false)
const speakerEnabled = ref(true)
const voiceError = ref('')
const audioInputDevices = ref<AudioInputOption[]>([])
const selectedAudioInputId = ref('')
const peerVolumes = ref<Record<string, number>>({})
const mutedPeerIds = ref<Record<string, boolean>>({})
const voicePeerStates = ref<Record<string, 'Connecting' | 'Connected' | 'Failed'>>({})
const voiceAudioReceived = ref<Record<string, boolean>>({})
let localAudioStream: MediaStream | undefined
const voicePeers = new Map<string, VoicePeer>()
let voiceSyncTask: Promise<void> | undefined
let voiceSyncPending = false
const voiceIceServers = ref<RTCIceServer[]>([])
const playersCollapsed = ref(false)
const voiceCollapsed = ref(false)
const activePanel = ref<null | 'chat' | 'details' | 'voice' | 'report' | 'rules'>(null)
watch(() => messages.value.length, async () => {
  await nextTick()
  scrollChatListsToBottom()
}, { flush: 'post' })
watch(activePanel, async (panel) => {
  if (panel !== 'chat') return
  await nextTick()
  scrollChatListsToBottom()
})
const reportStep = ref(1)
const reportCategory = ref('')
const reportReason = ref('')
const reportNote = ref('')
const reportedPlayer = ref('')
watch(players, (current) => {
  if (!current.some(player => player.name === reportedPlayer.value)) {
    reportedPlayer.value = current.find(player => !player.own)?.name ?? ''
  }
}, { immediate: true })
const nextPuzzleGeometry = ref<PuzzleGeometry>('ClassicJigsaw')
const nextPuzzlePieceCount = ref(96)
const nextPuzzleImagePreset = ref('forest')
const nextPuzzleImageFile = ref<File | null>(null)
const nextPuzzleImagePreviewUrl = ref('')
const nextImageInput = ref<HTMLInputElement | null>(null)
const isNextImageDragging = ref(false)
watch(nextPuzzleImagePreset, preset => {
  if (preset === 'custom-pending' || !nextPuzzleImageFile.value) return
  nextPuzzleImageFile.value = null
  if (nextPuzzleImagePreviewUrl.value.startsWith('blob:')) URL.revokeObjectURL(nextPuzzleImagePreviewUrl.value)
  nextPuzzleImagePreviewUrl.value = preset.startsWith('upload-')
    ? `${api.base}/api/rooms/${encodeURIComponent(code.value)}/images/${preset}`
    : ''
})
const nextPuzzleShowGuides = ref(true)
const rulesSaved = ref(false)
watch([nextPuzzleGeometry, nextPuzzlePieceCount, nextPuzzleShowGuides, nextPuzzleImagePreset], () => {
  rulesSaved.value = false
}, { flush: 'sync' })
const rulesError = ref('')
const isSavingRules = ref(false)
const isStartPuzzleConfirmationOpen = ref(false)
const showReference = ref(false)
const viewportStyle = useRoomViewport()
const nativeFullscreen = ref(false)
const isExpanded = ref(false)
const isFullscreen = computed(() => nativeFullscreen.value || isExpanded.value)
const zoom = ref(100)
watch(() => roomState.value?.isPieceTrayOpen, (isOpen, wasOpen) => {
  if (wasOpen !== undefined && isOpen !== wasOpen) zoom.value = 100
})
const boardFrame = ref<HTMLElement>()
watch(boardFrame, (frame) => {
  // Completion or removal from the room can unmount an expanded board.
  if (!frame) isExpanded.value = false
})
const connectionState = ref<'current' | 'offline' | 'reconnecting' | 'syncing'>('syncing')
const roomLocale = computed(() => route.path.startsWith('/oda/') ? 'tr' : route.path.startsWith('/sala/') ? 'es' : 'en')
const connectionLabel = computed(() => connectionState.value === 'current' ? t('room.connected') : connectionState.value === 'offline' ? t('room.offline') : connectionState.value === 'reconnecting' ? t('room.reconnecting') : t('room.syncing'))
const connectionTitle = computed(() => connectionState.value === 'offline' ? t('room.offlineTitle') : connectionState.value === 'reconnecting' ? t('room.reconnectingTitle') : t('room.syncingTitle'))
const connectionDescription = computed(() => connectionState.value === 'offline' ? t('room.offlineDescription') : connectionState.value === 'reconnecting' ? t('room.reconnectingDescription') : t('room.syncingDescription'))
const reportCategories = [
  { id: 'report.behavior', label: 'report.behavior' },
  { id: 'report.image', label: 'report.image' },
  { id: 'report.technical', label: 'report.technical' },
]
const reportReasons = ['report.harassment', 'report.spam', 'report.blocking', 'report.other']

useSeoMeta({
  title: () => t('seo.roomTitle', { room: roomName.value }),
  description: () => t('seo.roomShareDescription'),
  robots: 'noindex, nofollow, noarchive',
})

const runtimeConfig = useRuntimeConfig()
useHead(() => ({
  htmlAttrs: { lang: socialLocales[roomLocale.value].language, dir: 'ltr', class: { 'room-overlay-open': !!activePanel.value || isExpanded.value } },
  meta: createSocialPreviewMeta({
    title: t('seo.roomShareTitle'),
    description: t('seo.roomShareDescription'),
    url: new URL(route.path, String(runtimeConfig.public.siteUrl)).href,
    locale: roomLocale.value,
    imageAlt: t('seo.socialImageAlt'),
  }),
}))

onMounted(async () => {
  document.addEventListener('fullscreenchange', syncFullscreenState)
  document.addEventListener('keydown', exitExpandedOnEscape)
  navigator.mediaDevices?.addEventListener?.('devicechange', refreshAudioInputs)
  void refreshAudioInputs()
  guestPreferences.load()
  await loadLocaleMessages(roomLocale.value)
  locale.value = roomLocale.value
  setLocaleCookie(roomLocale.value)
  joinName.value = guestNickname.value
  await restoreRoom()
})

onBeforeUnmount(() => {
  document.removeEventListener('fullscreenchange', syncFullscreenState)
  document.removeEventListener('keydown', exitExpandedOnEscape)
  navigator.mediaDevices?.removeEventListener?.('devicechange', refreshAudioInputs)
  if (rejoinPollTimer) clearTimeout(rejoinPollTimer)
  if (nextPuzzleImagePreviewUrl.value.startsWith('blob:')) URL.revokeObjectURL(nextPuzzleImagePreviewUrl.value)
  stopVoiceMedia()
  void connection.value?.stop()
})

async function restoreRoom() {
  connectionError.value = ''
  connectionState.value = 'syncing'
  const maxAttempts = 4
  for (let attempt = 1; attempt <= maxAttempts; attempt++) {
    try {
      const result = await api.request<RoomMemberResult>(`/api/rooms/${encodeURIComponent(code.value)}/resume`, { method: 'POST' })
      acceptRoomResult(result)
      await connectRoomHub()
      return
    } catch (error) {
      const status = (error as { status?: number; statusCode?: number }).statusCode ?? (error as { status?: number }).status
      if (status === 400 || status === 401 || status === 404) {
        requiresJoin.value = true
        connectionState.value = 'current'
        if (guestNickname.value.trim()) {
          joinName.value = guestNickname.value
          try {
            const approval = await api.request<{ status: string }>(`/api/rooms/${encodeURIComponent(code.value)}/rejoin-status`)
            if (approval.status === 'PendingApproval') {
              joinApprovalPending.value = true
              pollRejoinApproval()
              return
            }
            if (approval.status === 'Rejected') {
              joinApprovalRejected.value = true
              return
            }
          } catch { /* A new guest session has no rejoin approval record. */ }
          await joinRoom()
        }
        return
      }

      if (attempt < maxAttempts) {
        await new Promise(resolve => setTimeout(resolve, 300 * 2 ** (attempt - 1)))
        continue
      }

      connectionState.value = 'offline'
      connectionError.value = t('room.serverUnavailable')
    }
  }
}

async function joinRoom() {
  const displayName = joinName.value.trim()
  if (!displayName || isJoining.value) return
  isJoining.value = true
  entryError.value = ''
  try {
    guestPreferences.rememberNickname(displayName)
    const result = await api.request<RoomMemberResult | { status: 'ApprovalPending' }>(`/api/rooms/${encodeURIComponent(code.value)}/join`, {
      method: 'POST', body: { displayName },
    })
    if ('status' in result) {
      joinApprovalPending.value = true
      joinApprovalRejected.value = false
      pollRejoinApproval()
      return
    }
    joinApprovalPending.value = false
    joinApprovalRejected.value = false
    if (rejoinPollTimer) clearTimeout(rejoinPollTimer)
    acceptRoomResult(result)
    await connectRoomHub()
  } catch (error) {
    const status = (error as { status?: number; statusCode?: number }).statusCode ?? (error as { status?: number }).status
    entryError.value = status === 409 ? t('room.joinBusy') : t('room.joinFailed')
  } finally {
    isJoining.value = false
  }
}

function acceptRoomResult(result: RoomMemberResult) {
  roomState.value = result.room
  puzzleState.value = result.puzzle
  memberId.value = result.memberId
  const ownMember = result.room.members.find(member => member.id === result.memberId)
  if (ownMember) guestPreferences.rememberNickname(ownMember.displayName)
  guestPreferences.rememberRoom(code.value, roomLocale.value as 'tr' | 'en' | 'es')
  requiresJoin.value = false
  joinApprovalPending.value = false
  joinApprovalRejected.value = false
  dismissedComplete.value = false
}

async function connectRoomHub() {
  const { HubConnectionBuilder, LogLevel } = await import('@microsoft/signalr')
  await connection.value?.stop()
  messages.value = []
  chatError.value = ''
  const hub = new HubConnectionBuilder()
    .withUrl(`${api.base}/hubs/puzzle-room`, { withCredentials: true })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build()
  connection.value = hub
  hub.on('RoomUpdated', (snapshot: RoomSnapshot) => {
    roomState.value = snapshot
    void syncVoicePeers()
  })
  hub.on('VoiceSignalReceived', (senderId: string, type: VoiceSignalType, payload: string) => { void handleVoiceSignal(senderId, type, payload) })
  hub.on('VoiceRemoved', () => { stopVoiceMedia(); voiceError.value = t('room.voiceRemoved') })
  hub.on('RoomRemoved', () => {
    stopVoiceMedia()
    memberId.value = null
    requiresJoin.value = true
    connectionState.value = 'current'
    connectionError.value = ''
    void connection.value?.stop()
  })
  hub.on('PuzzleSnapshot', (snapshot: PuzzleSnapshot) => applyPuzzleSnapshot(snapshot))
  hub.on('ChatMessageReceived', (message: RoomChatMessageSnapshot) => mergeChatMessages([message]))
  hub.on('PieceDragStarted', ({ pieceIndex }: { pieceIndex: number }) => {
    const piece = puzzleState.value?.pieces.find(item => item.pieceIndex === pieceIndex)
    if (!piece) return
    remoteDrags.value = { ...remoteDrags.value, [pieceIndex]: { x: piece.x, y: piece.y, isOnBoard: piece.isOnBoard, sequence: 0 } }
  })
  hub.on('PieceDragUpdated', (event: { pieceIndex: number; x: number; y: number; isOnBoard: boolean; sequence: number }) => {
    const existing = remoteDrags.value[event.pieceIndex]
    if (existing && event.sequence <= existing.sequence) return
    remoteDrags.value = { ...remoteDrags.value, [event.pieceIndex]: event }
  })
  hub.on('PieceDragCanceled', ({ pieceIndex }: { pieceIndex: number }) => clearRemoteDrag(pieceIndex))
  hub.on('PuzzlePieceDropped', (drop: PuzzleDrop) => applyPuzzleDrop(drop))
  hub.on('PuzzleCompleted', (snapshot: PuzzleSnapshot) => applyPuzzleSnapshot(snapshot))
  hub.onreconnecting(() => {
    connectionState.value = 'reconnecting'
    resetVoicePeerConnections()
  })
  hub.onreconnected(async () => {
    connectionState.value = 'syncing'
    try {
      acceptRoomResult(await hub.invoke<RoomMemberResult>('JoinRoom', code.value))
      connectionState.value = 'current'
      connectionError.value = ''
      await refreshChatHistory(hub)
      await loadVoiceIceServers()
      await syncVoicePeers()
    } catch {
      connectionState.value = 'offline'
      connectionError.value = t('room.reconnectFailed')
    }
  })
  hub.onclose(() => { if (roomState.value && !requiresJoin.value) connectionState.value = 'offline' })
  await hub.start()
  acceptRoomResult(await hub.invoke<RoomMemberResult>('JoinRoom', code.value))
  connectionState.value = 'current'
  connectionError.value = ''
  await refreshChatHistory(hub)
  await loadVoiceIceServers()
  await syncVoicePeers()
}

function pollRejoinApproval() {
  if (rejoinPollTimer) clearTimeout(rejoinPollTimer)
  rejoinPollTimer = setTimeout(async () => {
    if (!requiresJoin.value || !joinApprovalPending.value) return
    try {
      const result = await api.request<{ status: string }>(`/api/rooms/${encodeURIComponent(code.value)}/rejoin-status`)
      if (result.status === 'Approved') {
        joinApprovalPending.value = false
        joinApprovalRejected.value = false
        rejoinPollTimer = undefined
        await joinRoom()
        return
      }
      if (result.status === 'Rejected') {
        joinApprovalPending.value = false
        joinApprovalRejected.value = true
        rejoinPollTimer = undefined
        return
      }
    } catch { /* Retry while the owner decision is pending. */ }
    pollRejoinApproval()
  }, 3000)
}

async function runRoomAction(method: string, ...args: unknown[]) {
  if (!connection.value || connection.value.state !== 'Connected') return
  try {
    roomState.value = await connection.value.invoke<RoomSnapshot>(method, ...args)
  } catch {
    voiceError.value = t('room.moderationFailed')
  }
}

function requestVoiceJoin() { voiceError.value = ''; return runRoomAction('RequestVoiceJoin') }
function approveVoice(id: string) { return runRoomAction('ApproveVoiceJoin', id) }
function rejectVoice(id: string) { return runRoomAction('RejectVoiceJoin', id) }
function kickFromVoice(id: string) { return runRoomAction('KickFromVoice', id) }
function approveRejoin(id: string) { return runRoomAction('ApproveRoomRejoin', id) }
function rejectRejoin(id: string) { return runRoomAction('RejectRoomRejoin', id) }
function kickMember(id: string) {
  if (import.meta.client && window.confirm(t('room.confirmKick'))) return runRoomAction('KickMember', id)
}

async function leaveVoice() {
  await runRoomAction('LeaveVoice')
  stopVoiceMedia()
}

async function loadVoiceIceServers() {
  if (!connection.value || connection.value.state !== 'Connected') return
  try {
    const servers = await connection.value.invoke<Array<{ urls: string[]; username?: string | null; credential?: string | null }>>('GetVoiceIceServers')
    voiceIceServers.value = servers.map(server => ({ urls: server.urls, username: server.username ?? undefined, credential: server.credential ?? undefined }))
  } catch {
    voiceIceServers.value = []
  }
}

async function refreshAudioInputs() {
  if (!import.meta.client || !navigator.mediaDevices?.enumerateDevices) return
  try {
    audioInputDevices.value = (await navigator.mediaDevices.enumerateDevices())
      .filter(device => device.kind === 'audioinput')
      .map(device => ({ deviceId: device.deviceId, label: device.label }))
    if (selectedAudioInputId.value && !audioInputDevices.value.some(device => device.deviceId === selectedAudioInputId.value))
      selectedAudioInputId.value = ''
  } catch {
    audioInputDevices.value = []
  }
}

function syncVoicePeers(): Promise<void> {
  voiceSyncPending = true
  if (!voiceSyncTask) {
    voiceSyncTask = (async () => {
      while (voiceSyncPending) {
        voiceSyncPending = false
        await syncVoicePeersOnce()
      }
    })().finally(() => { voiceSyncTask = undefined })
  }
  return voiceSyncTask
}

async function syncVoicePeersOnce() {
  const ownId = memberId.value
  const active = roomState.value?.members.filter(member => member.voiceStatus === 'Approved' && member.isConnected) ?? []
  if (!ownId || !active.some(member => member.id === ownId)) {
    stopVoiceMedia()
    return
  }
  const peers = active.filter(member => member.id !== ownId)
  const peerIds = new Set(peers.map(peer => peer.id))
  for (const [peerId, peer] of voicePeers) {
    if (!peerIds.has(peerId)) {
      closeVoicePeer(peer)
      voicePeers.delete(peerId)
      setVoiceAudioReceived(peerId, false)
      const remainingStates = { ...voicePeerStates.value }
      delete remainingStates[peerId]
      voicePeerStates.value = remainingStates
    }
  }
  for (const peer of peers) {
    if (voicePeers.has(peer.id)) continue
    const state = await createVoicePeer(peer.id)
    if (state.isOfferer) await sendPeerOffer(peer.id, state)
  }
}

async function createVoicePeer(peerId: string, generation = crypto.randomUUID()): Promise<VoicePeer> {
  const peerConnection = new RTCPeerConnection({ iceServers: voiceIceServers.value })
  const isOfferer = memberId.value.localeCompare(peerId) < 0
  if (isOfferer) peerConnection.addTransceiver('audio', { direction: 'sendrecv' })
  voicePeerStates.value = { ...voicePeerStates.value, [peerId]: 'Connecting' }
  const audio = new Audio()
  audio.autoplay = true
  audio.muted = !speakerEnabled.value || (mutedPeerIds.value[peerId] ?? false)
  audio.volume = (peerVolumes.value[peerId] ?? 100) / 100
  const state: VoicePeer = {
    connection: peerConnection,
    audio,
    pendingIce: [],
    generation,
    isOfferer,
    pendingRenegotiation: false,
    offerAttempts: 0,
  }
  const existingTrack = localAudioStream?.getAudioTracks()[0]
  const audioSender = peerConnection.getTransceivers().find(item => item.receiver.track.kind === 'audio')?.sender
  if (existingTrack && audioSender) await audioSender.replaceTrack(existingTrack)
  voicePeers.set(peerId, state)
  peerConnection.ontrack = event => {
    audio.srcObject = event.streams[0] ?? new MediaStream([event.track])
    if (!event.track.muted) setVoiceAudioReceived(peerId, true)
    event.track.onunmute = () => setVoiceAudioReceived(peerId, true)
    event.track.onmute = () => setVoiceAudioReceived(peerId, false)
    event.track.onended = () => setVoiceAudioReceived(peerId, false)
    void audio.play().catch(() => { voiceError.value = t('room.voicePlaybackTap') })
  }
  peerConnection.onicecandidate = event => {
    if (event.candidate) void sendVoiceSignal(peerId, 'ice', state, event.candidate.toJSON())
  }
  peerConnection.onconnectionstatechange = () => {
    const connectionState = peerConnection.connectionState
    voicePeerStates.value = {
      ...voicePeerStates.value,
      [peerId]: connectionState === 'connected' ? 'Connected' : connectionState === 'failed' ? 'Failed' : 'Connecting',
    }
    if (connectionState === 'connected' && state.offerRetryTimer) {
      clearTimeout(state.offerRetryTimer)
      state.offerRetryTimer = undefined
    }
    if (connectionState === 'failed') voiceError.value = t('room.voiceConnectionFailed')
  }
  peerConnection.onsignalingstatechange = () => {
    if (state.pendingRenegotiation && state.isOfferer && peerConnection.signalingState === 'stable') {
      state.pendingRenegotiation = false
      void sendPeerOffer(peerId, state, false)
    }
  }
  return state
}

async function sendPeerOffer(peerId: string, state: VoicePeer, retryIfUnconnected = true) {
  if (state.connection.signalingState !== 'stable') {
    state.pendingRenegotiation = true
    return
  }
  try {
    const offer = await state.connection.createOffer()
    await state.connection.setLocalDescription(offer)
    const delivered = await sendVoiceSignal(peerId, 'offer', state, state.connection.localDescription)
    if (!retryIfUnconnected) return
    state.offerRetryTimer = setTimeout(() => {
      if (voicePeers.get(peerId) !== state || state.connection.connectionState === 'connected') return
      if (state.offerAttempts >= 2) {
        voicePeerStates.value = { ...voicePeerStates.value, [peerId]: 'Failed' }
        voiceError.value = t('room.voiceConnectionFailed')
        return
      }
      closeVoicePeer(state)
      void (async () => {
        const retryState = await createVoicePeer(peerId)
        retryState.offerAttempts = state.offerAttempts + 1
        await sendPeerOffer(peerId, retryState)
      })().catch(() => { voiceError.value = t('room.voiceConnectionFailed') })
    }, delivered ? 5000 : 1200)
  } catch {
    voiceError.value = t('room.voiceConnectionFailed')
  }
}

async function sendVoiceSignal(peerId: string, type: VoiceSignalType, state: VoicePeer, value: unknown): Promise<boolean> {
  if (!connection.value || connection.value.state !== 'Connected') return false
  try {
    const delivered = await connection.value.invoke<boolean | undefined>('SendVoiceSignal', peerId, type, JSON.stringify({ generation: state.generation, value }))
    // Older API builds return no delivery receipt; treat that as sent and let the timeout retry.
    return delivered !== false
  }
  catch {
    voiceError.value = t('room.voiceConnectionFailed')
    return false
  }
}

async function handleVoiceSignal(senderId: string, type: VoiceSignalType, payload: string) {
  try {
    await syncVoicePeers()
    const envelope = JSON.parse(payload) as { generation?: string; value?: unknown }
    const generation = envelope.generation
    const signal = envelope.value
    if (!generation || signal === undefined) return
    let state = voicePeers.get(senderId)
    if (!state && isVoiceApproved.value && type !== 'answer') state = await createVoicePeer(senderId, generation)
    if (type === 'offer' && state?.generation !== generation) {
      if (state) closeVoicePeer(state)
      state = await createVoicePeer(senderId, generation)
    }
    if (!state || state.generation !== generation) return
    if (type === 'offer') {
      await state.connection.setRemoteDescription(signal as RTCSessionDescriptionInit)
      const audioTransceiver = state.connection.getTransceivers().find(item => item.receiver.track.kind === 'audio' && item.mid !== null)
      const localAudioTrack = localAudioStream?.getAudioTracks()[0]
      if (audioTransceiver && localAudioTrack) {
        audioTransceiver.direction = 'sendrecv'
        await audioTransceiver.sender.replaceTrack(localAudioTrack)
      }
      for (const candidate of state.pendingIce.splice(0)) await state.connection.addIceCandidate(candidate)
      const answer = await state.connection.createAnswer()
      await state.connection.setLocalDescription(answer)
      await sendVoiceSignal(senderId, 'answer', state, state.connection.localDescription)
    } else if (type === 'answer') {
      await state.connection.setRemoteDescription(signal as RTCSessionDescriptionInit)
      for (const candidate of state.pendingIce.splice(0)) await state.connection.addIceCandidate(candidate)
      if (state.offerRetryTimer) {
        clearTimeout(state.offerRetryTimer)
        state.offerRetryTimer = undefined
      }
    } else if (type === 'renegotiate') {
      if (state.isOfferer) await sendPeerOffer(senderId, state, false)
    } else {
      const candidate = signal as RTCIceCandidateInit
      if (state.connection.remoteDescription) await state.connection.addIceCandidate(candidate)
      else state.pendingIce.push(candidate)
    }
  } catch { voiceError.value = t('room.voiceConnectionFailed') }
}

async function toggleMicrophone() {
  if (!isVoiceApproved.value) return
  voiceError.value = ''
  if (microphoneEnabled.value) {
    microphonePending.value = false
    const track = localAudioStream?.getAudioTracks()[0]
    if (track) {
      await Promise.all([...voicePeers.values()].map(peer => peer.connection.getSenders().find(sender => sender.track?.kind === 'audio')?.replaceTrack(null)))
      track.stop()
    }
    localAudioStream = undefined
    microphoneEnabled.value = false
    return
  }
  microphonePending.value = true
  try {
    const audioConstraint: boolean | MediaTrackConstraints = selectedAudioInputId.value
      ? { deviceId: { exact: selectedAudioInputId.value } }
      : true
    localAudioStream = await navigator.mediaDevices.getUserMedia({ audio: audioConstraint, video: false })
    const track = localAudioStream.getAudioTracks()[0]
    if (!track) throw new Error('No audio input track')
    await replaceOutgoingAudioTrack(track)
    await renegotiateOutgoingAudio()
    microphoneEnabled.value = true
    await refreshAudioInputs()
  } catch {
    localAudioStream?.getTracks().forEach(track => track.stop())
    localAudioStream = undefined
    microphoneEnabled.value = false
    voiceError.value = t('room.microphonePermissionFailed')
  } finally {
    microphonePending.value = false
  }
}

async function selectAudioInput(deviceId: string) {
  selectedAudioInputId.value = deviceId
  if (!microphoneEnabled.value) return
  const previousStream = localAudioStream
  voiceError.value = ''
  try {
    const audioConstraint: boolean | MediaTrackConstraints = deviceId ? { deviceId: { exact: deviceId } } : true
    const nextStream = await navigator.mediaDevices.getUserMedia({ audio: audioConstraint, video: false })
    const nextTrack = nextStream.getAudioTracks()[0]
    if (!nextTrack) throw new Error('No audio input track')
    await replaceOutgoingAudioTrack(nextTrack)
    localAudioStream = nextStream
    previousStream?.getTracks().forEach(track => track.stop())
    await refreshAudioInputs()
  } catch {
    selectedAudioInputId.value = previousStream?.getAudioTracks()[0]?.getSettings().deviceId ?? ''
    voiceError.value = t('room.microphonePermissionFailed')
  }
}

async function replaceOutgoingAudioTrack(track: MediaStreamTrack | null) {
  await Promise.all([...voicePeers.values()].map(peer => {
    const transceivers = peer.connection.getTransceivers().filter(item => item.receiver.track.kind === 'audio')
    const sender = transceivers.find(item => item.mid !== null)?.sender
      ?? transceivers.find(item => item.sender.track?.kind === 'audio')?.sender
      ?? transceivers[0]?.sender
    return sender?.replaceTrack(track)
  }))
}

async function renegotiateOutgoingAudio() {
  for (const [peerId, peer] of voicePeers) {
    const transceiver = peer.connection.getTransceivers().find(item => item.receiver.track.kind === 'audio' && item.mid !== null)
      ?? peer.connection.getTransceivers().find(item => item.receiver.track.kind === 'audio')
    if (transceiver) transceiver.direction = 'sendrecv'
    if (peer.isOfferer) {
      await sendPeerOffer(peerId, peer, false)
    } else {
      await sendVoiceSignal(peerId, 'renegotiate', peer, { reason: 'microphone-enabled' })
    }
  }
}

function setParticipantVolume(participantId: string, volume: number) {
  const normalizedVolume = Math.max(0, Math.min(100, volume))
  peerVolumes.value = { ...peerVolumes.value, [participantId]: normalizedVolume }
  const peer = voicePeers.get(participantId)
  if (peer) peer.audio.volume = normalizedVolume / 100
}

function toggleParticipantMute(participantId: string) {
  const muted = !(mutedPeerIds.value[participantId] ?? false)
  mutedPeerIds.value = { ...mutedPeerIds.value, [participantId]: muted }
  const peer = voicePeers.get(participantId)
  if (peer) peer.audio.muted = !speakerEnabled.value || muted
}

function toggleSpeaker() {
  speakerEnabled.value = !speakerEnabled.value
  voicePeers.forEach((peer, peerId) => {
    peer.audio.muted = !speakerEnabled.value || (mutedPeerIds.value[peerId] ?? false)
    if (speakerEnabled.value) void peer.audio.play().catch(() => { voiceError.value = t('room.voicePlaybackTap') })
  })
}

function closeVoicePeer(peer: VoicePeer) {
  if (peer.offerRetryTimer) clearTimeout(peer.offerRetryTimer)
  peer.connection.close()
  peer.audio.pause()
  peer.audio.srcObject = null
}

function setVoiceAudioReceived(peerId: string, isReceiving: boolean) {
  const next = { ...voiceAudioReceived.value }
  if (isReceiving) next[peerId] = true
  else delete next[peerId]
  voiceAudioReceived.value = next
}

function resetVoicePeerConnections() {
  for (const peer of voicePeers.values()) closeVoicePeer(peer)
  voicePeers.clear()
  voicePeerStates.value = {}
  voiceAudioReceived.value = {}
}

function stopVoiceMedia() {
  localAudioStream?.getTracks().forEach(track => track.stop())
  localAudioStream = undefined
  microphoneEnabled.value = false
  resetVoicePeerConnections()
}

function applyPuzzleSnapshot(snapshot: PuzzleSnapshot) {
  if (!puzzleState.value || snapshot.stateVersion >= puzzleState.value.stateVersion) puzzleState.value = snapshot
  remoteDrags.value = {}
}

function applyPuzzleDrop(drop: PuzzleDrop) {
  if (!puzzleState.value || drop.stateVersion < puzzleState.value.stateVersion) return
  const pieces = puzzleState.value.pieces.map((piece: PuzzlePiece) => piece.pieceIndex === drop.pieceIndex
    ? { ...piece, x: drop.x, y: drop.y, isOnBoard: drop.isOnBoard, isPlaced: drop.isPlaced }
    : piece)
  puzzleState.value = {
    ...puzzleState.value,
    pieces,
    placedCount: drop.placedCount,
    stateVersion: drop.stateVersion,
    completedAtUtc: drop.completedAtUtc,
  }
  clearRemoteDrag(drop.pieceIndex)
}

function clearRemoteDrag(pieceIndex: number) {
  const { [pieceIndex]: _removed, ...remaining } = remoteDrags.value
  remoteDrags.value = remaining
}

async function beginPieceDrag(pieceIndex: number) {
  if (connection.value?.state !== 'Connected') throw new Error(t('room.offlineDescription'))
  return await connection.value.invoke<string>('BeginPieceDrag', pieceIndex)
}

function updatePieceDrag(pieceIndex: number, operationId: string, x: number, y: number, isOnBoard: boolean) {
  if (connection.value?.state === 'Connected') {
    void connection.value.send('UpdatePieceDrag', pieceIndex, operationId, x, y, isOnBoard).catch(() => undefined)
  }
}

async function endPieceDrag(pieceIndex: number, operationId: string, x: number, y: number, isOnBoard: boolean) {
  if (connection.value?.state !== 'Connected') throw new Error(t('room.offlineDescription'))
  return await connection.value.invoke<PuzzleDrop>('EndPieceDrag', pieceIndex, operationId, x, y, isOnBoard)
}

async function sendMessage() {
  const text = chatDraft.value.trim()
  const hub = connection.value
  if (!text || !hub || hub.state !== 'Connected' || isSendingMessage.value) return

  isSendingMessage.value = true
  chatError.value = ''
  try {
    await hub.invoke('SendChatMessage', text)
    chatDraft.value = ''
  } catch {
    chatError.value = t('room.chatSendFailed')
  } finally {
    isSendingMessage.value = false
  }
}

async function copyInvite() {
  const inviteUrl = window.location.href
  copyError.value = ''
  try {
    if (!navigator.clipboard?.writeText) throw new Error('Clipboard API unavailable')
    await navigator.clipboard.writeText(inviteUrl)
  } catch {
    const textarea = document.createElement('textarea')
    textarea.value = inviteUrl
    textarea.setAttribute('readonly', '')
    textarea.style.position = 'fixed'
    textarea.style.opacity = '0'
    document.body.appendChild(textarea)
    textarea.select()
    const copiedToClipboard = document.execCommand('copy')
    textarea.remove()
    if (!copiedToClipboard) {
      copyError.value = t('room.copyFailed')
      copied.value = false
      return
    }
  }

  copied.value = true
  window.setTimeout(() => copied.value = false, 1800)
}

async function refreshChatHistory(hub: HubConnection) {
  try {
    const history = await hub.invoke<RoomChatMessageSnapshot[]>('GetChatHistory')
    mergeChatMessages(history)
    chatError.value = ''
  } catch {
    chatError.value = t('room.chatLoadFailed')
  }
}

function mergeChatMessages(incoming: RoomChatMessageSnapshot[]) {
  const merged = new Map(messages.value.map(message => [message.id, message]))
  for (const message of incoming) {
    merged.set(message.id, {
      id: message.id,
      name: message.displayName,
      time: new Date(message.createdAtUtc).toLocaleTimeString(locale.value, { hour: '2-digit', minute: '2-digit' }),
      text: message.content,
      own: message.senderMemberId === memberId.value,
      createdAtUtc: message.createdAtUtc,
    })
  }
  messages.value = [...merged.values()].sort((left, right) =>
    new Date(left.createdAtUtc).getTime() - new Date(right.createdAtUtc).getTime())
}

function scrollChatListsToBottom() {
  for (const list of [desktopChatList.value, mobileChatList.value]) {
    if (list) list.scrollTop = list.scrollHeight
  }
}

function openReport() {
  activePanel.value = 'report'
  reportStep.value = 1
}

function submitReport() {
  // Report data is not submitted until the backend endpoint is implemented.
  reportStep.value = 3
}

function closePanel() {
  activePanel.value = null
}

function openRules() {
  if (!roomState.value || !canManageRoom.value) return
  nextPuzzleGeometry.value = roomState.value.nextPuzzleGeometry
  nextPuzzlePieceCount.value = roomState.value.nextPuzzlePieceCount
  nextPuzzleImagePreset.value = roomState.value.nextPuzzleImagePreset
  nextPuzzleImageFile.value = null
  if (nextPuzzleImagePreviewUrl.value.startsWith('blob:')) URL.revokeObjectURL(nextPuzzleImagePreviewUrl.value)
  nextPuzzleImagePreviewUrl.value = roomState.value.nextPuzzleImagePreset.startsWith('upload-')
    ? `${api.base}/api/rooms/${encodeURIComponent(code.value)}/images/${roomState.value.nextPuzzleImagePreset}`
    : ''
  nextPuzzleShowGuides.value = roomState.value.nextPuzzleShowPlacementGuides
  rulesSaved.value = false
  isStartPuzzleConfirmationOpen.value = false
  rulesError.value = ''
  activePanel.value = 'rules'
}

async function saveNextPuzzleSettings() {
  if (!connection.value || connection.value.state !== 'Connected' || !canManageRoom.value) return
  isSavingRules.value = true
  rulesError.value = ''
  try {
    await persistNextPuzzleSettings()
  } catch (error) {
    console.error('Failed to save next puzzle settings', error)
    if (!rulesError.value) rulesError.value = t('room.ruleSaveError')
  } finally {
    isSavingRules.value = false
  }
}

function selectNextPuzzleImage(event: Event) {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  input.value = ''
  acceptNextPuzzleImage(file)
}

function dropNextPuzzleImage(event: DragEvent) {
  isNextImageDragging.value = false
  acceptNextPuzzleImage(event.dataTransfer?.files?.[0])
}

function acceptNextPuzzleImage(file?: File) {
  if (isSavingRules.value) return
  if (!file) return
  rulesSaved.value = false
  if (!isValidPuzzleImage(file)) {
    rulesError.value = t('room.customImageError')
    return
  }
  if (nextPuzzleImagePreviewUrl.value.startsWith('blob:')) URL.revokeObjectURL(nextPuzzleImagePreviewUrl.value)
  nextPuzzleImageFile.value = file
  nextPuzzleImagePreset.value = 'custom-pending'
  nextPuzzleImagePreviewUrl.value = URL.createObjectURL(file)
  rulesError.value = ''
}

async function persistNextPuzzleSettings() {
  if (!connection.value || connection.value.state !== 'Connected') throw new Error('Room connection is not ready.')
  if (nextPuzzleImagePreset.value === 'custom-pending') {
    if (!nextPuzzleImageFile.value) throw new Error('Select a puzzle image first.')
    let uploadBlob: Blob
    try { uploadBlob = await preparePuzzleImage(nextPuzzleImageFile.value) }
    catch (error) {
      rulesError.value = t('create.imageReadError')
      throw error
    }
    const uploaded = await api.request<{ imagePreset: string }>(
      `/api/rooms/${encodeURIComponent(code.value)}/images`,
      { method: 'POST', body: uploadBlob, headers: { 'Content-Type': uploadBlob.type } },
    )
    nextPuzzleImagePreset.value = uploaded.imagePreset
    nextPuzzleImageFile.value = null
    if (nextPuzzleImagePreviewUrl.value.startsWith('blob:')) URL.revokeObjectURL(nextPuzzleImagePreviewUrl.value)
    nextPuzzleImagePreviewUrl.value = `${api.base}/api/rooms/${encodeURIComponent(code.value)}/images/${uploaded.imagePreset}`
  }
  roomState.value = await connection.value.invoke<RoomSnapshot>(
    'UpdateNextPuzzleSettings', nextPuzzleGeometry.value, nextPuzzlePieceCount.value,
    nextPuzzleShowGuides.value, nextPuzzleImagePreset.value,
  )
  rulesSaved.value = true
}

async function startPuzzleNow() {
  if (!connection.value || connection.value.state !== 'Connected' || !canManageRoom.value) return
  if (!isStartPuzzleConfirmationOpen.value) return
  isSavingRules.value = true
  rulesError.value = ''
  try {
    await persistNextPuzzleSettings()
    acceptRoomResult(await connection.value.invoke<RoomMemberResult>('StartNextPuzzle'))
    activePanel.value = null
  } catch (error) {
    console.error('Failed to start a new puzzle', error)
    if (!rulesError.value) rulesError.value = t('room.ruleSaveError')
  } finally {
    isSavingRules.value = false
  }
}

async function togglePieceTray() {
  if (!connection.value || connection.value.state !== 'Connected' || !roomState.value || !canManageRoom.value) return
  try {
    roomState.value = await connection.value.invoke<RoomSnapshot>('SetPieceTrayOpen', !roomState.value.isPieceTrayOpen)
  } catch {
    connectionError.value = t('room.ruleSaveError')
  }
}

async function startNextPuzzle() {
  if (!connection.value || connection.value.state !== 'Connected' || !canManageRoom.value) return
  try {
    acceptRoomResult(await connection.value.invoke<RoomMemberResult>('StartNextPuzzle'))
    activePanel.value = null
  } catch {
    connectionError.value = t('room.ruleSaveError')
  }
}

async function retryConnection() {
  if (requiresJoin.value) return
  if (connection.value?.state === 'Connected') return
  await restoreRoom()
}

async function toggleFullscreen() {
  if (!boardFrame.value) return
  if (isExpanded.value) { isExpanded.value = false; return }
  if (document.fullscreenElement) { await document.exitFullscreen(); return }
  if (boardFrame.value.requestFullscreen && document.fullscreenEnabled) {
    try {
      await boardFrame.value.requestFullscreen()
      syncFullscreenState()
      return
    } catch {
      // Some mobile browsers expose the API but reject fullscreen for elements.
    }
  }
  isExpanded.value = true
}
function syncFullscreenState() { nativeFullscreen.value = document.fullscreenElement === boardFrame.value }
function exitExpandedOnEscape(event: KeyboardEvent) {
  if (event.key === 'Escape') isExpanded.value = false
}
</script>

<style scoped>
.room-app { min-height: 100dvh; padding-bottom: 0; }
.room-entry { min-height: calc(100svh - 72px); display: grid; justify-items: center; align-content: start; padding-top: clamp(64px, 12vh, 128px); }
.room-entry-card { width: min(100%, 500px); padding: clamp(24px, 4vw, 36px); border: 1px solid var(--line); border-radius: 22px; box-shadow: 0 16px 48px #26342c0c; }
.room-entry-card h1 { margin: 9px 0 10px; font-size: clamp(26px, 4vw, 34px); letter-spacing: -.035em; }
.room-entry-card > .muted { margin: 0 0 24px; line-height: 1.6; }
.approval-status { padding: 13px 15px; border-radius: 12px; background: var(--green-soft); color: var(--green); font-size: 13px; line-height: 1.5; }
.room-entry-card .form-label { display: block; margin-bottom: 7px; }
.room-entry-card .form-control { min-height: 48px; }
.room-entry-card .btn { margin-top: 14px; min-height: 48px; }
.room-page { padding-top: 22px; padding-bottom: 24px; }
.room-heading { display: flex; align-items: center; justify-content: space-between; gap: 28px; margin-bottom: 15px; }
.room-heading h1 { margin: 0; font-size: 20px; letter-spacing: -.02em; }
.room-heading p { margin: 6px 0 0; color: var(--muted); font-size: 13px; }
.room-progress-summary { display: flex; align-items: center; gap: 22px; min-width: 340px; }
.sync-badge { border: 0; background: transparent; color: var(--green); font-size: 12px; cursor: pointer; }
.sync-badge.offline, .sync-badge.reconnecting, .sync-badge.syncing { color: var(--amber); }
.progress-info { width: 200px; display: grid; grid-template-columns: 1fr auto; gap: 4px 12px; font-size: 12px; }
.progress-info span { text-align: right; color: var(--green); }
.progress-track { grid-column: 1 / -1; height: 5px; overflow: hidden; border-radius: 99px; background: #d9ddd4; }
.progress-track span { height: 100%; display: block; border-radius: inherit; background: var(--green); }
.prototype-banner { margin: 0 0 14px; padding: 8px 12px; border-radius: 9px; color: #74603b; background: var(--amber-soft); font-size: 11px; }
.room-main { display: grid; grid-template-columns: minmax(0, 1fr) 304px; align-items: stretch; gap: 18px; }
.room-workspace { display: flex; min-width: 0; flex-direction: column; }
.board-card { flex: 1 1 auto; padding: 15px; background: #e8e8df; }
.board-toolbar { display: flex; align-items: center; justify-content: space-between; margin-bottom: 11px; color: var(--muted); font-size: 12px; }
.board-toolbar div { display: flex; align-items: center; gap: 14px; }
.board-toolbar-actions { flex-wrap: wrap; justify-content: flex-end; gap: 8px !important; }
.board-toolbar button, .expand-button { padding: 3px; border: 0; background: transparent; color: var(--ink); cursor: pointer; }
.view-reference-button { display: inline-flex; align-items: center; gap: 6px; }
.view-reference-button svg { width: 16px; height: 16px; fill: none; stroke: currentColor; stroke-width: 1.7; stroke-linecap: round; stroke-linejoin: round; }
.expand-button { width: 34px; height: 34px; display: grid; place-items: center; border-radius: 9px !important; background: var(--surface) !important; }
.expand-button svg, .fullscreen-control svg { width: 20px; height: 20px; display: block; fill: none; stroke: currentColor; stroke-width: 1.8; stroke-linecap: round; stroke-linejoin: round; }
.board-frame { position: relative; width: 100%; margin: 0; overflow: hidden; border-radius: 6px; background: #e8e8df; }
.board-art { width: 100%; --grid-size: 10%; }
.board-grid { position: absolute; inset: 0; background-image: linear-gradient(to right, #f7f3e69c 1px, transparent 1px), linear-gradient(to bottom, #f7f3e69c 1px, transparent 1px); background-size: 10% 12.5%; }
.placed-piece { position: absolute; width: 10%; height: 12.5%; border-radius: 16px; box-shadow: inset 0 0 0 1px #fff8, 0 2px 7px #26342c30; background: #87a18d; clip-path: polygon(10% 0, 35% 0, 35% 15%, 43% 23%, 58% 23%, 66% 15%, 66% 0, 94% 0, 94% 34%, 100% 34%, 100% 74%, 66% 74%, 66% 100%, 28% 100%, 28% 73%, 0 73%, 0 25%, 10% 25%); }
.placed-a { left: 55%; top: 38%; }.placed-b { left: 72%; top: 58%; }.placed-c { left: 42%; top: 73%; }
.reference-watermark { position: absolute; z-index: 3; inset: 0; display: grid; place-items: center; color: #ffffffe0; background: #24342935; font-weight: 700; font-size: clamp(18px, 3vw, 32px); text-shadow: 0 2px 6px #1118; }
.board-lock { position: absolute; z-index: 4; inset: 0; display: grid; place-items: center; color: var(--amber); background: #f6f3eaa8; font-size: 14px; font-weight: 700; }
.board-footer { position: relative; display: flex; align-items: center; justify-content: flex-end; min-height: 54px; padding-top: 8px; color: var(--muted); font-size: 11px; }
.zoom-control { display: flex; align-items: center; gap: 6px; padding: 4px; border: 1px solid var(--line); border-radius: 12px; background: var(--surface); color: var(--ink); box-shadow: 0 3px 10px #26342c0c; }
.zoom-control button { width: 36px; height: 36px; display: grid; place-items: center; padding: 0; border: 0; border-radius: 8px; background: transparent; color: inherit; font-size: 18px; line-height: 1; cursor: pointer; }
.zoom-control button:disabled { color: var(--muted); opacity: .45; cursor: default; }
.zoom-control .zoom-value { min-width: 48px; color: var(--ink); text-align: center; font-variant-numeric: tabular-nums; }
.zoom-control .fullscreen-control { width: 42px; height: 40px; margin-left: 3px; border-radius: 9px; background: var(--green); color: white; }
.zoom-control .fullscreen-control:hover { background: #355b47; }
.board-frame:is(:fullscreen, .board-expanded) { width: 100%; height: 100dvh; max-width: none; display: flex; align-items: center; justify-content: center; border-radius: 0; background: var(--surface-muted); }
.board-frame:is(:fullscreen, .board-expanded) :deep(.puzzle-canvas-shell) { width: 100%; max-width: none; height: 100%; margin: 0; }
.board-frame:is(:fullscreen, .board-expanded) :deep(.puzzle-canvas-host) { height: 100%; border-radius: 0; }
.board-frame.board-expanded { position: fixed; z-index: 40; inset: var(--room-viewport-top, 0px) 0 auto; height: var(--room-viewport-height, 100dvh); }
.fullscreen-exit { position: absolute; z-index: 10; top: max(14px, env(safe-area-inset-top)); left: max(14px, env(safe-area-inset-left)); width: 46px; height: 46px; display: grid; place-items: center; border: 1px solid #ffffff70; border-radius: 14px; background: #203129d9; color: #fff; box-shadow: 0 4px 16px #0003; cursor: pointer; }
.fullscreen-exit svg { width: 23px; height: 23px; fill: none; stroke: currentColor; stroke-width: 2; stroke-linecap: round; }
.pieces-card { margin-top: 14px; padding: 14px 16px 12px; }
.pieces-header { display: flex; align-items: center; justify-content: space-between; gap: 10px; }
.pieces-header h2 { margin: 0; font-size: 13px; }
.pieces-header div { display: flex; gap: 12px; }
.pieces-header button { padding: 3px; border: 0; background: transparent; color: var(--muted); font-size: 11px; cursor: pointer; }
.pieces-header button.active { color: var(--green); font-weight: 700; }
.pieces-strip { min-height: 104px; display: flex; gap: 14px; overflow-x: auto; padding: 12px 0 5px; scrollbar-width: thin; }
.tray-piece { min-width: 66px; height: 82px; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 4px; padding: 5px; border: 1px solid transparent; border-radius: 11px; background: transparent; cursor: pointer; }
.tray-piece.selected { border-color: var(--green); background: var(--green-soft); }
.tray-piece.locked { border-color: #8b7695; background: #eee8f1; }
.piece-art { width: 44px; height: 44px; display: block; background: #87a18d; clip-path: polygon(14% 0, 35% 0, 35% 12%, 44% 20%, 57% 20%, 65% 12%, 65% 0, 88% 0, 88% 34%, 100% 34%, 100% 75%, 66% 75%, 66% 100%, 31% 100%, 31% 75%, 0 75%, 0 28%, 14% 28%); filter: drop-shadow(0 3px 2px #15261b35); }
.piece-color-1 { background: #a8c9d3; }.piece-color-2 { background: #aaa0b6; }.piece-color-3 { background: #6f9477; }
.tray-piece small { color: var(--green); white-space: nowrap; font-size: 9px; }.tray-piece.locked small { color: #796588; }
.keyboard-hint { margin: 12px 0 0; color: var(--muted); text-align: center; font-size: 11px; }
.room-sidebar { display: flex; flex-direction: column; height: 100%; min-height: 0; overflow: hidden; }
.sidebar-section { padding: 18px; border-bottom: 1px solid var(--line); }
.sidebar-section:last-child { border-bottom: 0; }
.sidebar-heading { display: flex; align-items: center; justify-content: space-between; gap: 8px; margin-bottom: 14px; }
.sidebar-heading h2, .sidebar-section h2 { margin: 0; font-size: 14px; }
.sidebar-section > h2 { margin-bottom: 10px; }
.sidebar-collapse-toggle { display: flex; align-items: center; justify-content: space-between; gap: 8px; width: 100%; padding: 0; border: 0; background: transparent; color: inherit; text-align: left; font: inherit; cursor: pointer; }
.collapse-chevron { color: var(--muted); font-size: 17px; line-height: 1; }
.collapsible-section-content { min-height: 0; }
.sidebar-heading > span { color: var(--muted); font-size: 10px; }
.sidebar-heading button { border: 0; background: transparent; font-size: 18px; cursor: pointer; }
.player-list { display: grid; gap: 13px; margin-bottom: 16px; }
.player-row { display: flex; align-items: center; gap: 10px; min-width: 0; }
.player-avatar { width: 34px; height: 34px; flex: none; display: grid; place-items: center; border-radius: 11px; color: white; font-size: 13px; font-weight: 700; }
.player-avatar.green { background: #426b54; }.player-avatar.purple { background: #7b6984; }.player-avatar.gold { background: #8d6834; }
.player-meta { min-width: 0; display: grid; gap: 3px; }.player-meta strong { font-size: 12px; }.player-meta small { color: var(--muted); font-size: 10px; }
.player-status { margin-left: auto; color: var(--muted); font-size: 14px; }
.player-status.speaking { color: #8e7398; }
.rejoin-requests { display: grid; gap: 7px; margin: 12px 0 16px; }.rejoin-requests > p { margin: 0; color: var(--muted); font-size: 11px; font-weight: 700; }.rejoin-request { display: flex; flex-wrap: wrap; align-items: center; gap: 6px; padding: 7px; border-radius: 9px; background: var(--surface-muted); font-size: 11px; }.rejoin-request strong { flex: 1 1 100%; }.rejoin-request button { padding: 4px 7px; border: 1px solid var(--line); border-radius: 7px; background: var(--surface); color: var(--ink); font-size: 10px; cursor: pointer; }
.room-code-row { display: flex; align-items: center; justify-content: space-between; gap: 8px; padding-top: 13px; color: var(--muted); font-size: 10px; }
.room-code-row button { display: grid; place-items: center; flex: none; width: 30px; height: 30px; border: 1px solid var(--line); border-radius: 9px; background: var(--surface); color: var(--green); cursor: pointer; }
.room-code-row button:hover { border-color: var(--green); background: var(--green-soft); }
.room-code-row button svg { width: 15px; height: 15px; fill: none; stroke: currentColor; stroke-width: 1.8; stroke-linecap: round; stroke-linejoin: round; }
.copy-error, .chat-error { margin: 5px 0; }
.voice-section-heading { position: relative; display: flex; align-items: center; gap: 8px; margin-bottom: 10px; }
.voice-section-heading > h2 { min-width: 0; flex: 1 1 auto; margin: 0; font-size: 14px; }
.voice-section-heading > .voice-controls { flex: 0 1 auto; }
.voice-section-heading .voice-control-actions { justify-content: flex-end; }
.voice-section p { margin: 0 0 11px; color: var(--muted); font-size: 11px; line-height: 1.5; }
.voice-section h2 small { color: var(--amber); font-size: 10px; font-weight: 600; }
.voice-approval-requests { display: grid; gap: 6px; margin-bottom: 10px; }.voice-approval-row { display: flex; align-items: center; gap: 6px; font-size: 11px; }.voice-approval-row strong { flex: 1; }.voice-approval-row button { width: 26px; height: 26px; border: 1px solid var(--line); border-radius: 7px; background: var(--surface); color: var(--ink); cursor: pointer; }
.players-section, .voice-section { flex: 0 0 auto; }
.chat-section { display: flex; flex: 1 1 auto; flex-direction: column; min-height: 0; padding-bottom: 14px; }
.chat-section .sidebar-heading { margin-bottom: 5px; }
.chat-list { display: grid; flex: 1 1 0; align-content: start; gap: 9px; height: 0; max-height: none; min-height: 0; overflow-y: auto; overscroll-behavior: contain; padding: 6px 0 10px; }
.chat-empty { margin: 5px 0 12px; color: var(--muted); font-size: 11px; line-height: 1.5; }
.chat-date { margin: 7px 0; color: var(--muted); text-align: center; font-size: 10px; }
.chat-message { padding: 11px 12px; border-radius: 13px; background: var(--surface-muted); }
.chat-message.own { background: var(--green-soft); }
.chat-message > div { display: flex; justify-content: space-between; gap: 8px; font-size: 10px; }
.chat-message time { color: var(--muted); }
.chat-message p { margin: 6px 0 0; font-size: 11px; line-height: 1.45; overflow-wrap: anywhere; }
.chat-form { display: flex; flex: 0 0 42px; align-items: center; gap: 8px; height: 42px; padding: 0 10px 0 12px; border: 1px solid var(--line); border-radius: 11px; background: #f8f7f2; }
.chat-form input { min-width: 0; flex: 1; border: 0; outline: 0; background: transparent; font-size: 11px; }
.chat-form button { border: 0; background: transparent; color: var(--green); cursor: pointer; }
.chat-form button:disabled { opacity: .4; cursor: not-allowed; }
.report-link { margin-top: 13px; padding: 0; border: 0; background: transparent; color: var(--muted); font-size: 10px; cursor: pointer; }
.mobile-room-nav { display: none; }
.modal-backdrop { position: fixed; z-index: 20; inset: var(--room-viewport-top, 0px) 0 auto; height: var(--room-viewport-height, 100dvh); container: room-viewport / size; display: flex; align-items: center; justify-content: center; padding: 24px; background: #1f2a2380; }
.room-drawer { width: min(100%, 470px); box-sizing: border-box; max-height: min(100%, 780px); overflow: auto; padding: 20px 22px 24px; border-radius: 21px; background: var(--surface); box-shadow: 0 20px 70px #10201535; }
.rules-drawer { width: min(100%, 510px); }
.rules-drawer .drawer-header { align-items: flex-start; }
.rules-drawer .drawer-header h2 { margin: 0 0 6px; }
.rules-drawer .drawer-header p { margin: 0; font-size: 12px; line-height: 1.5; }
.rules-form { display: grid; gap: 9px; }
.rules-form .form-label { margin: 6px 0 0; }
.rules-form .form-control { min-height: 46px; }
.rules-toggle-row { display: flex; align-items: center; justify-content: space-between; gap: 18px; margin: 9px 0; padding: 15px 0; border-top: 1px solid var(--line); border-bottom: 1px solid var(--line); }
.rules-toggle-row > div { display: grid; gap: 4px; font-size: 13px; }
.rules-toggle-row small { color: var(--muted); font-size: 11px; line-height: 1.45; }
.rules-form .toggle { width: 48px; min-width: 48px; height: 28px; flex: 0 0 48px; display: flex; align-items: center; padding: 3px; border: 0; border-radius: 99px; background: #a4aaa2; cursor: pointer; }
.rules-form .toggle span { width: 22px; height: 22px; flex: 0 0 22px; border-radius: 50%; background: white; transition: transform .2s; }
.rules-form .toggle.on { background: var(--green); }
.rules-form .toggle.on span { transform: translateX(20px); }
.rules-form .toggle:focus-visible { outline: 3px solid #5e8b71; outline-offset: 3px; }
.rules-drawer .sr-only { position: absolute; width: 1px; height: 1px; padding: 0; margin: -1px; overflow: hidden; clip: rect(0, 0, 0, 0); white-space: nowrap; border: 0; }
.custom-image-control { display: grid; grid-template-columns: minmax(0, 1fr) auto; align-items: center; gap: 12px; padding: 11px; border: 1px solid var(--line); border-radius: 12px; background: var(--surface-muted); }
.custom-image-control.has-preview { grid-template-columns: 64px minmax(0, 1fr) auto; }
.custom-image-control.dragging { border-color: var(--green); background: var(--green-soft); }
.custom-image-preview { width: 64px; height: 54px; border-radius: 8px; object-fit: cover; }
.custom-image-control > div { display: grid; gap: 4px; min-width: 0; }
.custom-image-control strong { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-size: 12px; }
.custom-image-control small, .start-now-warning { color: var(--muted); font-size: 11px; line-height: 1.45; }
.custom-image-control > .btn { min-height: 38px; padding: 8px 11px; font-size: 11px; }
.start-puzzle-confirmation { display: grid; gap: 8px; padding: 14px; border: 1px solid var(--green); border-radius: 12px; background: var(--green-soft); }
.start-puzzle-confirmation p { margin: 0 0 4px; color: var(--ink); font-size: 13px; line-height: 1.5; }
.start-now-warning { margin: 4px 0 -3px; }
.start-now-button { border: 1px solid var(--line); }
.success-note { margin: 2px 0; color: var(--green); font-size: 12px; }
.drawer-grabber { display: none; width: 40px; height: 4px; margin: -7px auto 13px; border-radius: 99px; background: #deddd4; }
.drawer-header { display: flex; align-items: center; justify-content: space-between; margin-bottom: 17px; }
.drawer-header h2 { margin: 0; font-size: 20px; }.drawer-header button { border: 0; background: transparent; font-size: 25px; cursor: pointer; }
.voice-status { display: grid; gap: 6px; margin-bottom: 14px; padding: 14px; border-radius: 13px; background: var(--surface-muted); color: var(--muted); font-size: 13px; }.voice-status.active { background: var(--green-soft); color: var(--green); }.voice-status small { padding-left: 26px; font-size: 11px; }
.drawer-actions { display: flex; gap: 8px; margin-bottom: 12px; }.drawer-actions > * { flex: 1; font-size: 12px; }
.chat-drawer { display: flex; flex-direction: column; height: min(78dvh, 680px); min-height: 0; max-height: 100%; overflow-y: auto; }
.chat-drawer .drawer-header, .chat-drawer .voice-status, .chat-drawer .drawer-actions, .chat-drawer .chat-error, .chat-drawer .chat-form { flex: 0 0 auto; }
.drawer-chat-list { display: grid; flex: 1 1 auto; align-content: start; gap: 9px; min-height: 0; overflow-y: auto; overscroll-behavior: contain; margin: 12px 0; }
.details-drawer h3 { margin: 18px 0 6px; font-size: 17px; }.details-drawer > .muted { margin: 0 0 16px; font-size: 12px; line-height: 1.5; }
.details-drawer .player-list { margin: 19px 0; }.drawer-voice { padding-top: 18px; border-top: 1px solid var(--line); }.drawer-voice h3 { margin: 0 0 5px; }.drawer-voice p { font-size: 12px; }
.drawer-bottom-actions { display: flex; justify-content: space-between; margin-top: 22px; padding-top: 15px; border-top: 1px solid var(--line); font-size: 12px; }.drawer-bottom-actions button, .drawer-bottom-actions a { border: 0; background: transparent; color: var(--muted); cursor: pointer; }
.report-modal { position: relative; width: min(100%, 490px); max-height: 100%; overflow: auto; padding: 28px; box-shadow: 0 20px 70px #10201535; }.report-modal h2 { margin: 0 32px 10px 0; font-size: 23px; }.report-modal > p { color: var(--muted); font-size: 13px; line-height: 1.5; }.report-close { position: absolute; top: 19px; right: 20px; border: 0; background: transparent; color: var(--muted); font-size: 25px; cursor: pointer; }
.report-modal fieldset { display: grid; gap: 9px; margin: 20px 0; padding: 0; border: 0; }.report-modal legend { margin-bottom: 9px; font-size: 13px; font-weight: 650; }.report-option { width: 100%; min-height: 46px; padding: 9px 12px; border: 1px solid var(--line); border-radius: 11px; background: var(--surface); text-align: left; font-size: 12px; cursor: pointer; }.report-option.selected { border-color: var(--green); background: var(--green-soft); font-weight: 650; }.report-reasons { display: grid; gap: 9px; margin: 18px 0; }.report-textarea { width: 100%; min-height: 96px; margin-bottom: 15px; padding: 12px; border: 1px solid var(--line); border-radius: 12px; background: #f8f7f2; resize: vertical; }.report-success { width: 58px; height: 58px; display: grid; place-items: center; margin-bottom: 18px; border-radius: 17px; background: var(--green-soft); color: var(--green); font-size: 26px; }.report-summary { display: grid; gap: 6px; margin: 18px 0; padding: 16px; border-radius: 13px; background: var(--surface-muted); font-size: 12px; }.report-summary span { color: var(--muted); }
.connection-banner { position: fixed; z-index: 30; right: 18px; bottom: 18px; width: min(410px, calc(100vw - 36px)); display: grid; gap: 10px; padding: 18px; border: 1px solid #e8d9b9; border-radius: 17px; background: var(--surface); box-shadow: 0 12px 40px #25372c28; }.connection-banner strong { font-size: 15px; }.connection-banner span { color: var(--muted); font-size: 12px; line-height: 1.5; }
.completion-page { padding-top: 30px; }.completion-sync { margin-bottom: 34px; color: var(--green); text-align: right; font-size: 12px; }.completion-page > .eyebrow { margin: 0 0 14px; }.completion-page > h1 { margin: 0; font-size: clamp(40px, 5vw, 58px); }.completion-layout { display: grid; grid-template-columns: 1.7fr .8fr; gap: 26px; margin-top: 30px; }.completion-art { padding: 20px; }.completion-art p { margin: 16px 0 0; color: var(--muted); text-align: center; font-size: 12px; }.completion-card { padding: 24px; }.completion-card h2 { margin: 0 0 19px; font-size: 18px; }.completion-progress { display: flex; justify-content: space-between; font-size: 12px; }.completion-progress strong { color: var(--green); }.completion-card .progress-track { margin: 10px 0 20px; }.completion-card .player-list { margin: 19px 0; }.completion-card > .muted { margin: 16px 0; font-size: 12px; line-height: 1.5; }.completion-card .btn + .btn { margin-top: 10px; }
.connection-banner .btn { min-height: 42px; }
@media (max-width: 1050px) { .room-main { grid-template-columns: minmax(0, 1fr) 280px; gap: 12px; }.sidebar-section { padding: 14px; }.room-progress-summary { min-width: 300px; gap: 10px; }.progress-info { width: 170px; } }
@media (max-width: 760px) {
  .room-app { padding-bottom: 76px; }.room-entry { min-height: calc(100svh - 64px); padding: 42px 18px 30px; }.room-entry-card { padding: 24px 20px; border-radius: 19px; }.room-page { width: 100%; padding: 15px 0 0; }.room-heading { display: block; padding: 0 16px; }.room-heading h1 { font-size: 18px; }.room-heading p { font-size: 11px; }.room-progress-summary { min-width: 0; display: grid; grid-template-columns: auto 1fr; gap: 12px; margin-top: 14px; }.progress-info { width: auto; }.prototype-banner { margin: 12px 16px; font-size: 10px; }.room-main { display: block; }.room-sidebar { display: none; }.board-card { padding: 11px 13px; border-radius: 0; }.board-toolbar { align-items: flex-start; font-size: 10px; }.board-toolbar-actions { max-width: 78%; gap: 8px 10px !important; }.board-toolbar div { gap: 8px; }.board-frame { width: 100%; }.board-art { aspect-ratio: 1.1; }.board-grid { background-size: 10% 12.5%; }.placed-piece { width: 10%; height: 12.5%; }.board-footer { min-height: 48px; }.zoom-control { gap: 4px; }.zoom-control button { width: 33px; height: 34px; }.zoom-control .fullscreen-control { width: 40px; height: 38px; }.pieces-card { margin-top: 10px; padding: 13px 15px; border-radius: 18px; }.pieces-strip { min-height: 91px; gap: 9px; }.tray-piece { min-width: 62px; height: 75px; }.mobile-room-nav { position: fixed; z-index: 10; right: 0; bottom: 0; left: 0; height: 68px; display: grid; grid-template-columns: repeat(3, 1fr); align-items: center; border-top: 1px solid var(--line); background: var(--surface); padding-bottom: env(safe-area-inset-bottom); }.mobile-room-nav button { display: grid; justify-items: center; gap: 3px; border: 0; background: transparent; font-size: 17px; cursor: pointer; }.mobile-room-nav span { font-size: 10px; font-weight: 650; }.voice-section-heading { align-items: flex-start; flex-direction: column; }.voice-section-heading > .voice-controls { width: 100%; }.voice-section-heading .voice-control-actions { justify-content: flex-start; }.modal-backdrop { align-items: flex-end; padding: 0; }.room-drawer { width: 100%; max-height: calc(100% - 8px); padding: 11px 22px max(24px, env(safe-area-inset-bottom)); border-radius: 22px 22px 0 0; }.drawer-grabber { display: block; }.chat-drawer { min-height: 0; max-height: calc(100% - 8px); }.drawer-chat-list { max-height: none; overflow-y: auto; }.report-modal { width: 100%; max-height: calc(100% - 8px); padding: 24px 20px max(22px, env(safe-area-inset-bottom)); border-radius: 22px 22px 0 0; }.completion-page { padding: 20px 16px; }.completion-sync { margin-bottom: 23px; }.completion-layout { grid-template-columns: 1fr; gap: 15px; margin-top: 20px; }.completion-art { padding: 12px; }.completion-art .puzzle-art { aspect-ratio: 1.15; }.completion-card { padding: 20px; }
}
/* Keep the composer and close control reachable above a tall keyboard. */
@container room-viewport (max-height: 440px) {
  .chat-drawer .voice-status, .chat-drawer > .btn { display: none; }
  .chat-drawer .drawer-header { margin-bottom: 4px; }
  .chat-drawer { padding-top: 10px; padding-bottom: 10px; }
}
</style>

