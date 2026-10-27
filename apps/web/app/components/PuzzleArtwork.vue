<template>
  <div class="puzzle-art" :class="`puzzle-art-${scene}`" :aria-label="alt" role="img">
    <img class="puzzle-art-photo" :src="imageSrc || resolvedImageSrc" :alt="alt" draggable="false">
    <span v-if="showGrid" class="puzzle-grid" />
  </div>
</template>

<script setup lang="ts">
const props = withDefaults(defineProps<{ scene?: 'forest' | 'coast' | 'garden'; imageSrc?: string; alt?: string; showGrid?: boolean; highResolution?: boolean }>(), {
  scene: 'forest',
  alt: 'Puzzle preview',
  showGrid: true,
  highResolution: false,
})

const imageSources = {
  forest: '/images/puzzles/alpine-lake.png',
  coast: '/images/puzzles/coast.png',
  garden: '/images/puzzles/garden.png',
} as const
const highResolutionImageSources = {
  forest: '/images/puzzles/alpine-lake-hd.jpg',
  coast: '/images/puzzles/coast-hd.jpg',
  garden: '/images/puzzles/garden-hd.jpg',
} as const

const resolvedImageSrc = computed(() => props.highResolution ? highResolutionImageSources[props.scene] : imageSources[props.scene])
</script>
