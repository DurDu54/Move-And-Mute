# Image upload verification — 2026-10-27

Environment: local Nuxt on 127.0.0.1:3000, ASP.NET Core on 5228, PostgreSQL, persistent Docker volume `moveandmute-puzzle-images-local`. Browser evidence used separate IAB owner and Chrome guest cookie sessions. Local room: `9L7MGP`.

## Defects reproduced and corrected

- P1: actual JPEG upload returned HTTP 500 because the manually started API's `/app` bind mount was read-only. The local API now has a writable persistent image volume outside the source bind mount. The optional local Compose API profile mounts persistent storage explicitly.
- P1: retry after an API restart failed the connected-owner check. The create form now resumes the same existing room before retrying and does not create a replacement room.
- P2: an already open reference image could continue showing the previous puzzle image after another user started a new puzzle. Its image object is now a Vue shallow ref; the open viewer changes as soon as the new image decodes. This was reproduced with two browsers and retested with another uploaded PNG without reloading the guest.
- P2: missing Turkish upload/reset translations rendered raw keys. The touched create/room/help key sets now match across tr/en/es.

Other focused fixes: corrupt images are decoded before room creation; upload controls cannot change during an in-flight save; failed image decoding has a translated message; failed image downloads have a reload control; starting a new puzzle uses an explicit in-panel confirmation; settings cannot point to a missing asset or another room's asset; initial image settings and puzzle reset are committed in one database save.

## Passed by actual browser interaction

- Select a JPEG through the real file chooser, create a room, reach the connected owner view, and load its uploaded reference image (320×180) from the API.
- Upload PNG from Game rules, save for next puzzle, confirm that the current JPEG URL stays unchanged, reopen settings and load the pending PNG from the server.
- Start the pending PNG, reload the page, and load the same PNG from the server again.
- Upload WebP through the file chooser, save it, restart the API, and reopen its pending server preview (320×180).
- Cancel and confirm the in-panel start action; start the WebP; join from independent Chrome guest; load the same WebP after guest refresh.
- Upload a full-size `garden-hd.jpg` through the owner UI; inspect a loaded 1672-pixel-wide uploaded reference on the guest.
- After fixing the stale reference defect, start another PNG while the guest reference is open. The guest's DOM image URL changed to the new upload and decoded (320 pixels wide), without guest navigation/reload.
- Select a truncated PNG during room creation: show a translated decode error, stay on create-room, and confirm no room named `Upload Corrupt QA` exists in PostgreSQL.
- Select a truncated PNG in Game rules and save: show the same translated decode error and preserve the accepted puzzle.
- Independent guest view does not expose owner game-rule controls. Cross-user chat delivery and chat persistence after refresh were also observed.
- Temporarily move only the disposable room's accepted PNG file out of the storage path, reload the guest, and observe a translated failure plus Reload image control. Restore the same file, click Reload image, and observe a decoded 320-pixel-wide reference without page reload. The test file was restored before continuing.
- Drag a textured piece from the guest tray onto the board. The piece appears on both browsers; PostgreSQL board state advanced from version 6 to 7 and contains one on-board piece. This verifies the accepted drop, not the entire continuous pre-drop drag stream or correct-slot snapping.

## API/build checks

`node apps/web/scripts/check-puzzle-upload.mjs` passed 33 checks using independent owner/guest cookies: all three formats, exact returned bytes, applying images, guest snapshot, missing cookie, non-owner actions, empty/truncated/unsupported/mismatched files, >10 MiB, missing asset, cross-room asset reference including surrounding whitespace, and preservation of accepted state on rejection. Private API rooms: `MYZ3GW`, `F4UAFY`.

ASP.NET Core build succeeded with zero warnings/errors. Nuxt production build succeeded using Node 24.22.1. Local Compose configuration, locale JSON parsing/key coverage, and `git diff --check` passed.

## Limits of this verification

The desktop QA agent independently reproduced the initial upload failure and observed next-puzzle PNG save, owner/guest membership, and chat. Its further native-browser steps were blocked by window availability, then Chrome file-access permission and the agent usage limit. The implementation agent completed the actual upload checks using IAB plus a separate Chrome guest.

The mobile QA agent could not access IAB in its child environment and reported that blocker; it performed independent read-only contract review. A real iOS/Android file chooser, actual mobile touch gameplay, the full playable/social regression, real voice media, and report submission were not established by this run. This upload verification is not a Puzzle release or capacity approval.
