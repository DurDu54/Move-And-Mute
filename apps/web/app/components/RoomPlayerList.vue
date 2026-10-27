<template>
  <div class="player-list">
    <div v-for="player in players" :key="player.id" class="player-row">
      <span class="player-avatar" :class="player.color">{{ player.initial }}</span>
      <span class="player-meta">
        <strong>{{ player.name }}{{ player.own ? ` · ${t('room.you')}` : '' }}</strong>
        <small>{{ player.voiceStatus === 'Approved' ? t('room.voiceMember') : player.voiceStatus === 'PendingApproval' ? t('room.voiceRequesting') : player.own ? t('room.yourMicOff') : t('room.micOff') }}</small>
      </span>
      <span class="player-status" :class="{ speaking: player.voiceStatus === 'Approved' }">{{ player.voiceStatus === 'Approved' ? '▥' : '♩̸' }}</span>
      <span v-if="canModerate && !player.own" class="player-moderation">
        <button v-if="player.voiceStatus === 'PendingApproval'" type="button" :aria-label="t('room.approveVoice')" :title="t('room.approveVoice')" @click="emit('approveVoice', player.id)">✓</button>
        <button v-if="player.voiceStatus === 'PendingApproval'" type="button" :aria-label="t('room.rejectVoice')" :title="t('room.rejectVoice')" @click="emit('rejectVoice', player.id)">×</button>
        <button v-else-if="player.voiceStatus === 'Approved'" type="button" :aria-label="t('room.removeFromVoice')" :title="t('room.removeFromVoice')" @click="emit('kickVoice', player.id)">♩̸</button>
        <button type="button" :aria-label="t('room.kickMember')" :title="t('room.kickMember')" @click="emit('kickMember', player.id)">⏏</button>
      </span>
    </div>
  </div>
</template>

<script setup lang="ts">
defineProps<{
  players: Array<{ id: string; name: string; initial: string; color: string; own?: boolean; voiceStatus: 'NotRequested' | 'PendingApproval' | 'Approved' }>
  canModerate?: boolean
  t: (key: string) => string
}>()
const emit = defineEmits<{
  approveVoice: [memberId: string]
  rejectVoice: [memberId: string]
  kickVoice: [memberId: string]
  kickMember: [memberId: string]
}>()
</script>

<style scoped>
.player-list { display: grid; gap: 13px; margin-bottom: 16px; }
.player-row { display: flex; align-items: center; gap: 10px; min-width: 0; }
.player-avatar { width: 34px; height: 34px; flex: none; display: grid; place-items: center; border-radius: 11px; color: white; font-size: 13px; font-weight: 700; }
.player-avatar.green { background: #426b54; }.player-avatar.purple { background: #7b6984; }.player-avatar.gold { background: #8d6834; }
.player-meta { min-width: 0; display: grid; gap: 3px; }.player-meta strong { font-size: 12px; }.player-meta small { color: #758078; font-size: 10px; }
.player-status { margin-left: auto; color: #758078; font-size: 14px; }.player-status.speaking { color: #8e7398; }
.player-moderation { display: flex; gap: 2px; }.player-moderation button { width: 25px; height: 25px; padding: 0; border: 1px solid var(--line); border-radius: 7px; background: var(--surface); color: var(--ink); font-size: 13px; cursor: pointer; }
</style>
