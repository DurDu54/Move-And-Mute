# Move & Mute

## Project intent

Rebuild Move & Mute as a maintainable web product, with a possible mobile client later. The current public site centers on discovering and creating rooms, joining with an invite code, and playing Puzzle and Ludo as a guest.

## Working agreements

- Treat the user as the final product owner and architecture decision maker. Agents may research, compare options, and recommend; they must not present an unapproved option as an accepted decision.
- Keep unresolved product and architecture choices explicit. Once the user accepts a consequential architecture choice, record it in `docs/decisions/` as a short ADR.
- Prefer the simplest design that meets the agreed product requirements. Do not introduce microservices or infrastructure complexity without a concrete need.
- Keep web UI concerns separate from domain and application behavior so a future mobile client can reuse the backend contracts and business rules.
- Use the user's stated experience with .NET, Vue, MSSQL, PostgreSQL, EF Core, and linq2db as relevant context, not as a reason to skip comparing alternatives.
- Do not invent customer research, priorities, compliance requirements, or acceptance criteria. Mark assumptions and ask the user when an unresolved choice materially changes scope.
- Keep agent work within its stated role. Coordinate through explicit proposals and handoffs; the human resolves cross-role conflicts.
- Work professionally: be concise, factual, respectful, and explicit about uncertainty. Never claim work, testing, or verification that was not actually done.
- Stay within the assigned task. Do not make unrelated edits, broaden scope, add dependencies, or perform large refactors without a concrete need and user agreement.
- When a decision is needed, present a preferred option, meaningful alternatives, and their tradeoffs. Do not turn a recommendation into an approved decision.
- Keep work reviewable: explain what changed, preserve existing conventions, and report blockers early instead of silently guessing.

## Post-implementation player QA

- At the end of every implementation task that changes room, puzzle, invite, player, chat, voice, report, upload, or responsive gameplay behavior, run a full playable/social regression with both player QA profiles described in `docs/qa/player-agents.md` and configured in `.codex/agents/`.
- Use two independent guest sessions in a local or explicitly designated test environment: a desktop room owner and a mobile invited guest. They are disposable test users, not accounts; never add registration, credentials, or persistent player profiles for QA.
- Keep the QA agents independent from the implementation: they exercise the product and report findings, but do not patch code. Return their prioritized findings to the implementation agent, fix in-scope defects, and rerun affected scenarios with both users before calling the work complete.
- Cover the complete currently implemented playable and social flows, not only the changed screen. Exercise cross-user effects (server-approved puzzle state, live drag, chat, room settings, permissions, invite, refresh/reconnect) from both sessions where applicable.
- Mark a capability `not implemented` when it is a placeholder or has no end-to-end backend behavior; never report it as passed. Keep product defects, unimplemented scope, environment blockers, and suggestions separate. Do not claim a browser/device flow was exercised unless it was actually exercised.
- Use only local or explicitly designated test rooms; do not post test messages or alter production rooms. Avoid collecting or exposing real personal data. Report each defect with severity, exact reproduction steps, expected/actual result, affected viewport/session, and available evidence.
- If the browser/test environment is unavailable, report the exact blocked scenarios and continue with independent code/contract review where possible; do not silently skip the quality gate.

## Product constraints

- This product will never have accounts, registration, login, passwords, OAuth, or account recovery. Do not add account flows or an identity provider at any stage.
- Keep the product lightweight and focused on casual entertainment. Do not add profiles, social graphs, monetization, or other large product systems without the user's explicit direction.
- The server is authoritative for room state and puzzle/game state. Clients send actions and render server-approved state; they must not be trusted as the source of truth.
- The user must be able to refresh or reconnect and resume the same guest room from the latest server-approved state. Room and puzzle state must survive application-server restarts; use PostgreSQL + EF Core for durable accepted state, and do not trust browser storage as the game source of truth.
- Puzzle piece dragging is shared live: while a player holds and moves a piece, other players in that room must see it move before it is dropped. Final drop and placement are confirmed by the server.
- Puzzle pieces are moved by desktop pointer drag or mobile touch drag. Keyboard-based piece movement is not required.
- The first release is Puzzle only. Ludo is out of scope until Puzzle is fully playable in both desktop and mobile browsers.
- Puzzle piece geometry must be configurable. Do not build a Classic-only puzzle: preserve the observed shape choices Classic jigsaw, Triangles, Quadrilaterals, Pentagons, Hexagons, and Shattered glass.
- Initial UI locales are Turkish (`tr`), English (`en`), and Spanish (`es`). Keep visible product UI, help text, validation errors, accessibility labels, and SEO metadata ready for all three.
- Localized public/information pages include their locale in the URL (`/tr`, `/en`, `/es`). Live room URLs encode language with a translated path segment and no language-code prefix: `/room/{code}` for English, `/oda/{code}` for Turkish, and `/sala/{code}` for Spanish. The room invite URL determines the room UI language, including after refresh.
- Plan for up to 1,000 simultaneous connected players across many rooms on one server. Keep first-release operation single-host; do not require Redis, a realtime service, or multiple app nodes to meet this target. Do not claim a hardware minimum until a representative workload has been measured.
- Before claiming the Puzzle release gate is met, agree with the user on the complete playable flow and verify it in desktop and mobile browser layouts. Do not infer that visual responsiveness alone means the game is playable.
- Before claiming the 1,000-player target is met, verify it with a representative load test on the stated single-server configuration and report the workload, latency, resource use, and failure rate.
- Keep translations in locale catalogs with stable keys. Do not hard-code user-facing strings in components or mix translated UI with user-generated names/chat.
- Treat `docs/legal/data-inventory.md` as a cross-cutting product and persistence requirement. Every new personal-data field must have a documented purpose, legal basis to be confirmed, retention/deletion rule, access boundary, and data recipients; do not add collection or retention merely because it is convenient. Keep privacy notices separate from consent, and never claim a proposed retention period is legally mandatory without verifying the service's legal role and applicable rules.
- Keep account identity, authentication, payment, and marketing-profile data out of the system permanently. The guest flow may use bounded pseudonymous session data only as documented in the legal data inventory.
- A future native mobile client may be considered, but current mobile-browser support is a first-release requirement.

## Current status

The workspace has guest room creation/join/resume, persisted room and puzzle state, SignalR puzzle-room events, a draggable puzzle board, persisted room chat, and WebRTC voice signaling/media with owner approval. Voice controls, microphone selection, participant volume controls, and a local coturn profile are implemented. Local voice flow, actual two-browser media delivery, production TURN reachability, report submission, full desktop/mobile gameplay verification, and the 1,000-player capacity target remain unfinished or unverified. Nuxt + Vue, an ASP.NET Core modular monolith, PostgreSQL + EF Core, and SignalR are accepted. Authentication is permanently out of scope.

The user has accepted the product constraints and architecture choices recorded in `docs/decisions/`. Follow the remaining open decisions in `docs/architecture/open-decisions.md`.
