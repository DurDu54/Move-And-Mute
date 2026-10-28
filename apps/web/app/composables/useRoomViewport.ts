/** Keep room overlays inside the visible area when the software keyboard opens.
 * dvh alone does not follow the keyboard in browsers that resize only the
 * visual viewport. Preserve native pinch zoom instead of resizing into it.
 */
export function useRoomViewport() {
  const viewportStyle = ref<Record<string, string>>({})
  let frame = 0
  function measure() {
    const viewport = window.visualViewport
    if (viewport && Math.abs(viewport.scale - 1) > .01) return
    viewportStyle.value = {
      '--room-viewport-height': `${viewport?.height ?? window.innerHeight}px`,
      '--room-viewport-top': `${viewport?.offsetTop ?? 0}px`,
    }
  }
  function scheduleMeasure() {
    cancelAnimationFrame(frame)
    frame = requestAnimationFrame(measure)
  }
  onMounted(() => {
    measure()
    window.addEventListener('resize', scheduleMeasure)
    window.visualViewport?.addEventListener('resize', scheduleMeasure)
    window.visualViewport?.addEventListener('scroll', scheduleMeasure)
  })
  onBeforeUnmount(() => {
    cancelAnimationFrame(frame)
    window.removeEventListener('resize', scheduleMeasure)
    window.visualViewport?.removeEventListener('resize', scheduleMeasure)
    window.visualViewport?.removeEventListener('scroll', scheduleMeasure)
  })
  return viewportStyle
}
