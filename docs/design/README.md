# Design handoff

The initial Figma export arrived as PNG screenshots in `Tasarım.zip`. The source archive is kept by the user; normalized PNG copies are stored in `reference/` so they can be used in code review and implementation. The screenshots are visual references, not product requirements or implementation instructions. Product and architecture decisions remain in `docs/decisions/` and `docs/architecture/`.

## Screen inventory

| Reference | Coverage |
| --- | --- |
| [`01-homepage.png`](reference/01-homepage.png) | Guest name, create-room entry, invite-code entry, locale selector |
| [`02-create-room.png`](reference/02-create-room.png) | Room name/capacity/access, preset and uploaded image, six puzzle geometries, piece count, placement guides, preview |
| [`03-active-puzzle-room.png`](reference/03-active-puzzle-room.png) | Desktop puzzle board, pieces tray, guest list, invite, voice, chat, report |
| [`04-mobile-puzzle-room.png`](reference/04-mobile-puzzle-room.png) | Mobile board, piece tray, zoom controls, bottom navigation |
| [`05-mobile-chat-microphone-on.png`](reference/05-mobile-chat-microphone-on.png) | Mobile chat drawer and microphone state |
| [`06-mobile-room-details-microphone-off.png`](reference/06-mobile-room-details-microphone-off.png) | Mobile room details, guest list, invite, voice and report actions |
| [`07-join-by-room-code-full-room.png`](reference/07-join-by-room-code-full-room.png) | Join form, room preview, full-room state |
| [`08-form-validation-image-upload.png`](reference/08-form-validation-image-upload.png) | Room-name validation, upload progress and upload failure |
| [`09-connection-sync-states.png`](reference/09-connection-sync-states.png) | Disconnected, reconnecting, and server synchronization states |
| [`10-completed-puzzle.png`](reference/10-completed-puzzle.png) | Completed puzzle and next actions |
| [`11-report-flow.png`](reference/11-report-flow.png) | Report selection, reason/details, confirmation |

## Implementation status

The first UI pass covers the home, create-room, join, responsive room, chat/details/voice/report panels, completion view, and informational pages. Room/game/chat/voice/report data is still a visual prototype and is explicitly labeled in the UI; authoritative behavior must be connected to the .NET backend before the experience is treated as playable. The uploaded screenshot art is not reused as production imagery; puzzle illustrations in this pass are CSS stand-ins pending real, licensed image assets.
