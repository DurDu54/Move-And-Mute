<template>
  <div class="voice-controls" :class="{ compact }">
    <p v-if="error" class="voice-control-error" role="status">{{ error }}</p>
    <div class="voice-control-actions">
      <button type="button" class="voice-control-button microphone" :class="{ enabled: microphoneEnabled, pending: microphonePending }" :aria-label="microphonePending ? t('room.microphonePending') : microphoneEnabled ? t('room.mute') : t('room.unmute')" :aria-pressed="microphoneEnabled" :aria-busy="microphonePending" :title="error || (microphonePending ? t('room.microphonePending') : microphoneEnabled ? t('room.mute') : t('room.unmute'))" :disabled="microphonePending" @click="emit('toggleMicrophone')">
        <svg viewBox="0 0 24 24" aria-hidden="true"><rect x="9" y="3" width="6" height="12" rx="3"/><path d="M5.5 11.5a6.5 6.5 0 0 0 13 0M12 18v3m-4 0h8"/><path v-if="!microphoneEnabled" d="m4 4 16 16"/></svg><span>{{ microphonePending ? t('room.microphonePending') : compact ? microphoneEnabled ? t('room.microphoneOnShort') : t('room.microphoneOffShort') : microphoneEnabled ? t('room.mute') : t('room.unmute') }}</span>
      </button>
      <button type="button" class="voice-control-button speaker" :class="{ enabled: speakerEnabled }" :aria-label="speakerEnabled ? t('room.speakerOff') : t('room.speakerOn')" :aria-pressed="speakerEnabled" :title="speakerEnabled ? t('room.speakerOff') : t('room.speakerOn')" @click="emit('toggleSpeaker')">
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 10v4h4l5 4V6l-5 4H4Z"/><path v-if="speakerEnabled" d="M16 9a5 5 0 0 1 0 6m2.5-8.5a8.5 8.5 0 0 1 0 11"/><path v-else d="m16 9 5 6m0-6-5 6"/></svg><span v-if="!compact">{{ speakerEnabled ? t('room.speakerOff') : t('room.speakerOn') }}</span>
      </button>
      <button v-if="!compact" type="button" class="voice-control-button leave" :aria-label="t('room.leaveVoice')" @click="emit('leaveVoice')">
        <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M10 17l5-5-5-5m5 5H3m9-9h7a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-7"/></svg><span>{{ t('room.leaveVoice') }}</span>
      </button>
    </div>

    <template v-if="!compact">
      <label class="voice-device-picker">
        <span class="voice-control-label">{{ t('room.audioInput') }}</span>
        <select id="voice-audio-input" class="form-control voice-audio-input" :value="selectedAudioInputId" @change="onInputChange">
          <option value="">{{ t('room.defaultAudioInput') }}</option>
          <option v-for="(device, index) in audioInputs" :key="device.deviceId || `input-${index}`" :value="device.deviceId">
            {{ device.label || t('room.microphoneNumber', { number: index + 1 }) }}
          </option>
        </select>
      </label>

      <section v-if="participants.length" class="voice-participant-levels" :aria-label="t('room.individualVolumes')">
        <h3 class="voice-control-label">{{ t('room.individualVolumes') }}</h3>
        <div v-for="participant in participants" :key="participant.id" class="voice-participant-volume">
          <div class="voice-volume-heading">
              <div class="voice-participant-identity"><span class="voice-participant-avatar" aria-hidden="true">{{ participant.name.slice(0, 1).toUpperCase() }}</span><div><strong>{{ participant.name }}</strong><small>{{ participant.audioReceiving ? t('room.voiceAudioReceiving') : participant.connectionState ? t(`room.voicePeer${participant.connectionState}`) : '' }}</small></div></div>
              <button class="participant-audio-toggle" type="button" :aria-label="participant.muted ? t('room.restoreParticipantAudio', { name: participant.name }) : t('room.silenceParticipant', { name: participant.name })" @click="emit('toggleParticipantMute', participant.id)">
              <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 10v4h4l5 4V6l-5 4H4Z"/><path v-if="participant.muted" d="m16 9 5 6m0-6-5 6"/><path v-else d="M16 9a5 5 0 0 1 0 6"/></svg><span>{{ participant.muted ? t('room.restoreAudio') : t('room.silenceAudio') }}</span>
            </button>
          </div>
          <div class="voice-volume-slider"><input type="range" min="0" max="100" step="5" :value="participant.volume" :aria-label="t('room.volumeFor', { name: participant.name })" :aria-valuetext="t('room.volumePercent', { value: participant.volume })" @input="onVolumeInput(participant.id, $event)"><output>{{ participant.volume }}%</output></div>
        </div>
      </section>
    </template>
  </div>
</template>

<script setup lang="ts">
type AudioInput = { deviceId: string; label: string }
type VoiceParticipant = { id: string; name: string; volume: number; muted: boolean; connectionState?: 'Connecting' | 'Connected' | 'Failed'; audioReceiving?: boolean }

withDefaults(defineProps<{
  compact?: boolean
  microphoneEnabled: boolean
  microphonePending?: boolean
  speakerEnabled: boolean
  audioInputs?: AudioInput[]
  selectedAudioInputId?: string
  participants?: VoiceParticipant[]
  error?: string
  t: (key: string, params?: Record<string, string | number>) => string
}>(), {
  compact: false,
  microphonePending: false,
  audioInputs: () => [],
  selectedAudioInputId: '',
  participants: () => [],
  error: '',
})

const emit = defineEmits<{
  toggleMicrophone: []
  toggleSpeaker: []
  leaveVoice: []
  selectAudioInput: [deviceId: string]
  setParticipantVolume: [participantId: string, volume: number]
  toggleParticipantMute: [participantId: string]
}>()

function onInputChange(event: Event) {
  emit('selectAudioInput', (event.target as HTMLSelectElement).value)
}

function onVolumeInput(participantId: string, event: Event) {
  emit('setParticipantVolume', participantId, Number((event.target as HTMLInputElement).value))
}
</script>

<style scoped>
.voice-controls { display: grid; gap: 12px; width: 100%; min-width: 0; }
.voice-controls.compact { display: block; }
.voice-control-actions { display: flex; flex-wrap: wrap; gap: 8px; }
.voice-control-button { min-height: 40px; display: inline-flex; align-items: center; justify-content: center; gap: 8px; padding: 0 12px; border: 1px solid var(--line); border-radius: 11px; background: #fff; color: var(--ink); font-size: 11px; font-weight: 650; white-space: nowrap; cursor: pointer; transition: background .15s ease, border-color .15s ease, color .15s ease; }
.voice-control-button:hover { border-color: var(--green); background: var(--green-soft); }
.voice-control-button:disabled { cursor: progress; opacity: .7; }
.voice-control-button svg, .voice-volume-heading button svg { width: 17px; height: 17px; fill: none; stroke: currentColor; stroke-width: 1.8; stroke-linecap: round; stroke-linejoin: round; flex: none; }
.voice-control-button.microphone.enabled { border-color: var(--green); background: var(--green-soft); color: var(--green); }
.voice-control-button.microphone.pending { border-color: #d7b96d; background: #fff8e6; color: #765b1d; }
.voice-control-button.speaker.enabled { border-color: var(--line); background: var(--surface-muted); }
.voice-control-button.leave { margin-left: auto; border-color: transparent; background: transparent; color: #8a433c; }
.voice-controls.compact .voice-control-actions { flex-wrap: nowrap; gap: 6px; }
.voice-controls.compact .voice-control-button { width: 34px; min-width: 34px; height: 34px; min-height: 34px; padding: 0; border-radius: 10px; }
.voice-controls.compact .voice-control-button.microphone { width: auto; min-width: 102px; padding: 0 9px; gap: 6px; font-size: 10px; }
.voice-controls.compact .voice-control-button.microphone span { overflow: hidden; text-overflow: ellipsis; }
.voice-controls.compact .voice-control-button svg { width: 16px; height: 16px; }
.voice-control-error { margin: 0; padding: 9px 11px; border: 1px solid #e7c7c1; border-radius: 10px; background: #fff5f2; color: #8a433c; font-size: 11px; line-height: 1.4; }
.voice-controls.compact .voice-control-error { position: absolute; z-index: 5; top: calc(100% + 5px); right: 0; width: max-content; max-width: min(300px, 80vw); box-shadow: 0 6px 20px #26342c18; }
.voice-control-label { margin: 0; color: var(--muted); font-size: 10px; font-weight: 700; }
.voice-device-picker { display: grid; gap: 6px; }
.voice-audio-input { width: 100%; min-height: 40px; padding: 7px 11px; border-radius: 10px; font-size: 12px; }
.voice-participant-levels { display: grid; gap: 8px; padding-top: 2px; }
.voice-participant-levels > h3 { margin: 0; }
.voice-participant-volume { display: grid; gap: 8px; padding: 10px 11px; border: 1px solid var(--line); border-radius: 12px; background: var(--surface-muted); }
.voice-volume-heading { display: flex; align-items: center; justify-content: space-between; gap: 8px; min-width: 0; }
.voice-participant-identity { display: flex; align-items: center; gap: 8px; min-width: 0; }
.voice-participant-avatar { display: grid; width: 30px; height: 30px; flex: none; place-items: center; border-radius: 10px; background: var(--green-soft); color: var(--green); font-size: 12px; font-weight: 750; }
.voice-participant-identity > div { display: grid; gap: 2px; min-width: 0; }
.voice-participant-identity strong { overflow: hidden; color: var(--ink); font-size: 11px; text-overflow: ellipsis; white-space: nowrap; }
.voice-participant-identity small { color: var(--muted); font-size: 9px; }
.voice-volume-heading button { display: inline-flex; align-items: center; gap: 4px; flex: none; padding: 6px 8px; border: 1px solid var(--line); border-radius: 8px; background: #fff; color: var(--ink); font-size: 10px; font-weight: 650; cursor: pointer; }
.voice-volume-heading button svg { width: 14px; height: 14px; }
.voice-volume-slider { display: flex; align-items: center; gap: 8px; }
.voice-volume-slider input[type="range"] { width: 100%; min-width: 0; accent-color: var(--green); }
.voice-volume-slider output { min-width: 34px; color: var(--muted); font-size: 10px; text-align: right; }
@media (max-width: 480px) {
  .voice-controls, .voice-controls * { min-width: 0; box-sizing: border-box; }
  .voice-controls:not(.compact) .voice-control-actions { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); }
  .voice-controls:not(.compact) .voice-control-button { width: 100%; min-width: 0; padding: 0 8px; font-size: 10px; }
  .voice-controls:not(.compact) .voice-control-button.leave { grid-column: 1 / -1; margin-left: 0; }
  .voice-volume-heading { flex-wrap: wrap; }
  .voice-volume-heading button.participant-audio-toggle { width: 36px; height: 34px; flex: 0 0 36px; justify-content: center; padding: 0; }
  .voice-volume-heading button.participant-audio-toggle span { display: none; }
  .voice-volume-heading button.participant-audio-toggle svg { width: 16px; height: 16px; }
  .voice-device-picker, .voice-audio-input, .voice-participant-levels, .voice-participant-volume { width: 100%; min-width: 0; max-width: 100%; box-sizing: border-box; }
}
</style>
