# Puzzle rendering optimization — 2026-10-29

## Change and evidence

The previous canvas renderer called `stage.batchDraw()` on every local pointer move and remote drag update. With the tray closed this redrew all pieces, recreated every guide `Path2D`, and clipped/rescaled the source image for every piece on every frame. Accepted drops also destroyed and rebuilt the board, pieces, and tray. At narrow widths, the fixed five-column tray had overlapping 60px hit rectangles.

The renderer now keeps stationary nodes, invalidates the affected layer, caches each piece in its own bounded bitmap, reuses parsed paths and tray thumbnails, and reconciles accepted positions without rebuilding unchanged nodes. Remote drags use full piece nodes rather than moving a tray thumbnail. Working images are bounded to 2048px on the longest edge and scene canvases to pixel ratio 2. Original reference images remain available.

The tray chooses two to five columns from available width, with disjoint 52px piece targets and 44px navigation controls. Local drag nodes survive other players' state updates. An outstanding drop blocks a second local drag; delayed/rejected operations and pointer cancellation restore input. Lost pointer capture finishes the outstanding drag at its latest position. Rejected-move feedback is translated in tr/en/es. A two-second stationary-hold heartbeat maintains the existing ten-second server lease. Camera changes reproject held pieces from world coordinates and rebase the pointer offset. Remote pieces remain selectable for server-approved retry after an expired hold. Server authority, live drag transport and durable accepted state are unchanged.

## Reproducible renderer check

Run `npm run check:puzzle-rendering` in `apps/web` (Node 24). `node scripts/check-puzzle-rendering.mjs --baseline` reads the renderer at Git HEAD for comparison; it therefore represents the pre-change baseline only while HEAD still points to that revision.

The test executes the component's TypeScript with the installed Konva implementation, synthetic pointer coordinates, controlled animation-frame flushing, and stubbed canvas pixel operations. Vue lifecycle/watch scheduling and browser input/hit testing are not exercised. These are scene-graph/draw-work measurements, **not elapsed rasterization time, FPS, or real-device measurements**.

384 pieces, guides enabled, tray closed, 120 simulated movement frames:

| Work | Before, local / remote | After, local / remote |
| --- | --- | --- |
| Board layer draws | 120 / 120 | 0 / 0 |
| Stationary piece layer draws | 120 / 120 | 0 / 0 |
| Tray layer draws | 120 / 120 | 0 / 0 |
| Drag layer draws | 120 / 120 | 120 / 119 |
| New guide path objects | 46,080 / 46,080 | 0 / 0 |
| Source-image piece draws | 46,080 / 46,080 | 0 / 0 |

The repeated initial remote coordinate explains the 119 draws: the unchanged position no longer invalidates a frame. Cached bitmap blits still occur for moving pieces.

Also passed: unchanged node identity after another player's drop, removal of remote ghost nodes, non-overlapping tray and arrow targets at 280/320/360/390/768px canvas widths, keeping the local drag across a snapshot update, delayed begin/drop sequencing, rejected begin recovery, pointer cancellation cleanup, cache invalidation on image/geometry changes, bounded working-image dimensions, stationary-hold heartbeat, preserved world coordinates across a 390→320px resize, and suppression of a delayed drop after puzzle replacement. Native touch delivery, browser canvas pixels and physical-device frame times require separate verification.

Nuxt production build passed under Node 24.22.1. `git diff --check` passed.

## Player QA

The user reports severe stutter and poor control on an iPhone 17. No physical iPhone was connected, so neither iPhone FPS nor actual touch usability is verified.

- **Desktop owner agent:** no browser scenarios completed. Child IAB was unavailable; native Brave acquisition hung for 521.7 seconds; subsequent Chrome creation remained unresolved and was interrupted. These are test-environment blockers, not product passes or defects.
- **Mobile guest agent:** Chrome creation hung for 389.8 seconds and was interrupted before viewport/touch capabilities could be read. No invite/join, touch placement, live movement, reference/zoom/fullscreen, refresh/reconnect, permissions, chat, upload, or voice-media flow was exercised.
- **Supplemental implementation-agent observation:** before the browser denial, created local private room `URPT4F` with 384 Classic pieces and visually observed the textured tray and guide board in IAB at 1280×720. This did not test dragging. The `localhost:3000` frontend versus `127.0.0.1:5228` API was a mismatched SameSite-cookie setup and produced duplicate guest membership; it is not a valid session-recovery test. Subsequent local browser QA must use the same hostname for web and API.
- **Final browser blocker:** the browser approval gate explicitly denied opening `http://127.0.0.1:3000`, reporting that the user declined origin access. All browser attempts were stopped; no alternative browser/address or direct-browser workaround was used. Resuming browser QA requires user permission.

### Independent code-review findings and response

1. **P2, hold expiration / remote ghost (code-supported, not browser-reproduced).** A stationary hold beyond the server's ten-second lease can expire without a cancellation event. The newly introduced remote selection guard/non-listening remote layer would make that stale visual unpickable. Removed that regression and added a two-second heartbeat while a local accepted drag is active. Deterministic test verifies renewal. Residual pre-existing limitation: browser suspension/network loss can still expire a lease without a server cancellation; the remote visual can persist until a new accepted action or snapshot. The server remains authoritative on retry.
2. **P2, resize during hold (code-supported, not browser-reproduced).** Camera changes could change the next drop's world coordinate. Held and pending nodes now reproject from their latest world positions, with pointer offsets rebased. Deterministic resize assertion passes. Physical rotation and host-toggled-tray interaction still need two-browser verification.
3. **NOT IMPLEMENTED, report submission.** Mobile QA confirmed `submitReport()` changes local UI state only; no backend submission. This existing release gap was not expanded into the optimization task.

A follow-up independent review was requested after both code findings were addressed, but the mobile agent hit its execution usage limit. The implementation agent ran the affected deterministic checks; neither player reran browser scenarios. The required full two-player quality gate remains blocked. This change does not establish the Puzzle release gate, real-device performance acceptance, voice-media delivery, or the 1,000-player capacity target.
