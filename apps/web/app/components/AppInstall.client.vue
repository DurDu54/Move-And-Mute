<template>
  <aside v-if="!installed && (available || ios || busy || failed)" class="app-install" :aria-label="t('install.title')">
    <img src="/brand/mark.svg" width="40" height="40" alt="" aria-hidden="true">
    <div class="install-copy">
      <strong>{{ t('install.title') }}</strong>
      <p>{{ t('install.description') }}</p>
      <p v-if="failed" class="form-error" role="status">{{ t('install.failed') }}</p>
      <details v-else-if="ios && !available" class="install-help">
        <summary>{{ t('install.iosAction') }}</summary>
        <p>{{ t('install.iosInstructions') }}</p>
      </details>
    </div>
    <button v-if="available || busy" class="btn" type="button" :disabled="busy" @click="install">
      {{ t(busy ? 'install.pending' : 'install.action') }}
    </button>
  </aside>
</template>

<script setup lang="ts">
const { t } = useI18n()
const { available, busy, failed, installed, ios, install } = useNuxtApp().$appInstall
</script>

<style scoped>
.app-install { display: flex; align-items: flex-start; gap: 12px; margin-top: 26px; padding-top: 22px; border-top: 1px solid var(--line); }
.app-install > img { flex: none; }
.install-copy { flex: 1; min-width: 0; }
.install-copy strong { font-size: 13px; font-weight: 650; }
.install-copy p { margin: 5px 0 0; color: var(--muted); font-size: 12px; line-height: 1.5; }
.install-copy .form-error { color: var(--red); }
.install-help { margin-top: 8px; font-size: 12px; }
.install-help summary { width: fit-content; min-height: 32px; padding-block: 6px; color: var(--green); font-weight: 650; cursor: pointer; }
.install-help summary:focus-visible { outline: 3px solid #79a487; outline-offset: 2px; border-radius: 3px; }
.app-install > .btn { min-height: 40px; padding-inline: 12px; font-size: 12px; }
@media (max-width: 380px) {
  .app-install { flex-wrap: wrap; }
  .app-install > .btn { margin-left: 52px; }
}
</style>
