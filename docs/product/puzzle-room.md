# Puzzle room: product baseline

## Source and confidence

This document is based on a read-only inspection of the public Move & Mute room experience on 2026-10-27. It records visible behavior, not an assumption that every control or edge case was exercised. The new product's accepted constraints are listed separately from existing-site observations.

## Accepted constraints

- No accounts, registration, login, passwords, OAuth, or account recovery at any point in the product's life.
- Keep the product lightweight and focused on casual entertainment.
- The server owns the authoritative room and game state.
- An accidental browser refresh or temporary network loss must return the same guest to the room and restore the latest server-approved puzzle state. Active room/puzzle state must also survive an application-server restart until the room expires.
- First release is Puzzle only.
- Ludo remains blocked until Puzzle is fully playable in both desktop and mobile browsers.
- Current mobile-browser support is part of the first release. A native app may be considered later.
- Capacity target: up to 1,000 simultaneous connected players across multiple rooms on one server. Voice chat is confirmed for the first release; define the expected fraction of players/rooms using voice in the representative capacity workload, including whether TURN media is relayed by this server.
- Initial interface languages: Turkish (`tr`), English (`en`), and Spanish (`es`).
- The first release includes user image uploads, room text chat, voice chat, and a report/complaint flow. These features require data inventory, access controls, and expiry/deletion rules documented in `docs/legal/data-inventory.md`.
- The application server is planned to be hosted in Türkiye. Storage, CDN, TURN/WebRTC, logging, and backup locations still need to be checked independently.

## Existing room structure observed

The inspected room has these visible areas and controls:

1. **Room header:** product/home link, game selector, appearance and sound controls, room settings, live status, leave-room action, room name and public invite code, invite action.
2. **Shared puzzle area:** puzzle title and new-puzzle action; piece count and completion progress; shared tray visibility; fullscreen, zoom, fit-board, and focus-board controls.
3. **Board and tray:** a shared board with loose pieces around it and a paginated piece tray. The inspected puzzle showed 48 pieces in Classic mode, with 10 tray items visible on a page.
4. **Interaction hints:** move pieces by pointer drag on desktop and touch drag on mobile. Keyboard-based piece movement is not required. The board also advertises pinch-to-zoom and pan.
5. **Room side panel:** player count, voice-chat section and join action, room text chat, message composer, and system messages.

The inspected room was public, live, and had one player at the time of viewing. This is a point-in-time observation only.

## New-room setup observed

The room creation form exposes these settings:

- Guest nickname and room name.
- Visibility: Public or Private (invite only).
- Capacity: 2, 4, 6, 8, 10, or 12 players; the inspected default was 8.
- Puzzle image: Coastal town, Mountain escape, Night adventure, or upload an image. The form states that uploaded photos are resized and allows up to 20 MB.
- Piece geometry: Classic jigsaw, Triangles, Quadrilaterals, Pentagons, Hexagons, or Shattered glass.
- Piece count: numeric stepper, default 48. The minimum, maximum, and valid increments were not visible in the inspected form and must be determined before implementing validation.
- Placement outlines: toggle to show piece outlines on the board without a ghost image; enabled by default in the inspected form.

The form also links to privacy information and says technical connection records are kept when a player joins. That is an observation of the current site, not an instruction to copy its data collection or policy into the rebuild.

## First-release product boundary

- The only game is Puzzle. Do not expose a functional Ludo entry point in the first release.
- Puzzle setup must let the room creator choose among the observed geometric piece styles, including Shattered glass. Do not hard-code Classic jigsaw.
- Keep puzzle image selection and upload in the product plan: built-in scenes plus an uploaded image are part of the observed setup flow. The 20 MB limit and automatic resizing are current-site behavior; confirm desired limits and image handling for the rebuild.
- Preserve the observed room setup choices as the baseline to reproduce: guest nickname, room name, public/private visibility, capacity, puzzle image, piece geometry, piece count, and placement outlines. Validate precise defaults and numeric limits with the user before implementation.
- A room is a shared session that guests can enter through an invite link or room code. The exact guest-name requirement and room privacy options are open decisions.
- A player action is sent to the backend. The backend validates it, durably updates the authoritative puzzle state, and broadcasts the accepted result to the room.
- On reconnect, the backend validates the existing guest session and sends the current room/puzzle snapshot. An interrupted drag returns to the piece's last accepted position.
- When a player drags a piece, everyone else in that room sees its live movement before release. The experience must not wait until the piece is dropped to synchronize it.
- Initial selectable piece counts are 48, 96, 192, and 384, matching the current prototype choices. The backend owns normalized piece positions and accepted placement; the browser owns rendering and responsive input.
- The board and piece tray must support desktop pointer interaction and mobile touch interaction. Keyboard-based piece movement is not required. Responsive layout alone does not meet the release gate.
- Puzzle completion, invalid placement, concurrent moves, reconnect behavior, room expiration, and puzzle generation rules need explicit acceptance criteria before implementation is considered complete.

## Existing features confirmed for first release

The inspected experience includes text chat and voice chat; the user confirmed both for the first release, along with user image uploads and a report/complaint flow. Their retention, moderation, and operational details remain to be decided. Public-room discovery, appearance, and sound settings remain scope choices for the simple entertainment product. Puzzle geometry and room-creation settings are part of the requested baseline.

## Suggested first-playable milestone

1. Create or join a room without an account.
2. Show a shared Puzzle board and a usable piece tray.
3. Move and place pieces with desktop pointer and mobile touch controls.
4. Keep all connected clients in sync from server-authoritative state.
5. Provide a clear completion state when the puzzle is solved.
6. Verify the agreed flow in desktop and mobile browsers before considering Ludo.

This milestone is a proposal. Exact game rules, interaction details, retention behavior, and acceptance criteria remain to be defined. Image upload, chat, voice chat, and report/complaint handling are confirmed first-release features.

## Capacity target

The user wants the site to support up to 1,000 users on one server. For planning, this is treated as 1,000 simultaneous connected players distributed across rooms (the current room form allows at most 12 players per room). Voice chat is in the first release; the expected simultaneous voice usage and whether media is relayed through TURN on the application server must be included in the capacity profile. A reliable minimum CPU/RAM/bandwidth specification cannot be stated before the event rate, image traffic, persistence needs, and voice-media path are known and measured.

Capacity acceptance must be demonstrated on the actual single-server configuration with a representative load: concurrent connections, expected room distribution, puzzle move and chat rates, reconnect bursts, and the agreed voice/TURN workload. Record the test workload, p95 event latency, CPU, memory, network throughput, errors, and disconnects. Do not claim the 1,000-player target based on connection count alone.
