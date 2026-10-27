<template>
  <div class="puzzle-art" :class="`puzzle-art-${scene}`" :aria-label="alt" role="img">
    <img class="puzzle-art-photo" :src="imageSrc" :alt="alt" draggable="false">
    <span v-if="showGrid" class="puzzle-grid" />
  </div>
</template>

<script setup lang="ts">
const props = withDefaults(defineProps<{ scene?: 'forest' | 'coast' | 'garden'; alt?: string; showGrid?: boolean }>(), {
  scene: 'forest',
  alt: 'Puzzle preview',
  showGrid: true,
})

const imageSources = {
  forest: '/images/puzzles/alpine-lake.png',
  coast: '/images/puzzles/coast.png',
  garden: '/images/puzzles/garden.png',
} as const

const imageSrc = computed(() => imageSources[props.scene])
</script>
