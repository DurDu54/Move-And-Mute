# Architecture decisions: open items

The user is the decision maker. Accepted consequential choices are recorded in `docs/decisions/`; all other implementation choices in this file remain open.

## Accepted product constraints

- No account or identity-management system at any point.
- Web frontend: Nuxt + Vue. Pre-render public SEO pages and keep live room gameplay client-rendered; see `docs/decisions/0001-web-client-nuxt.md`.
- Backend shape: ASP.NET Core modular monolith with API, Application, Domain, and Infrastructure boundaries; see `docs/decisions/0002-dotnet-modular-monolith.md`.
- Persistence: PostgreSQL + EF Core. Persist active room and puzzle state so it survives backend restarts; use in-memory state for the live hot path and durable writes for accepted changes; see `docs/decisions/0003-postgres-room-recovery.md`.
- Realtime transport: ASP.NET Core SignalR; see `docs/decisions/0004-signalr-realtime.md`.
- Puzzle is the only first-release game.
- Server-authoritative room and game state.
- Puzzle must be fully playable in desktop and mobile browsers before Ludo is considered.
- Puzzle geometry is configurable; the observed options are Classic jigsaw, Triangles, Quadrilaterals, Pentagons, Hexagons, and Shattered glass. The implementation must not be Classic-only.
- Capacity target is 1,000 simultaneous connected players across multiple rooms on a single server. The exact server hardware is open until workload is measured.
- User plans to host the application server in Türkiye. Region for object storage, CDN, TURN/WebRTC, logs, backups, and other processors is not yet established.
- First release includes user image uploads, room chat, voice chat, and a report/complaint flow; see `docs/legal/data-inventory.md` for persistence and privacy requirements.
- Initial interface locales are `tr`, `en`, and `es`.
- Public page locale routing and root browser-language behavior are selected: `/tr`, `/en`, `/es`; `/` detects a supported browser language and falls back to English. Room invite paths select their UI locale using translated route segments; see `docs/decisions/0006-localized-routing.md`.
- Privacy and legal data handling is a cross-cutting requirement: follow `docs/legal/data-inventory.md`; persist only purpose-bound, necessary records with explicit lifecycle and access controls. The current 730-day API/SignalR traffic-log schema is provisional until counsel confirms the operator's exact Law 5651 role and required field matrix before production launch.
- User-approved locale URL behavior: public/information pages use `/tr`, `/en`, and `/es`; live room URLs encode language using a translated path segment (`/room/{code}`, `/oda/{code}`, `/sala/{code}`) without a locale-code segment. The invite URL determines room language.
- Room lifecycle timing is selected: a lone-member room is recoverable for 1 hour; in a multi-member room, a disconnected member's seat is held for 30 minutes and the owner may remove that member sooner; if the owner leaves, ownership transfers after 5 minutes. See `docs/decisions/0007-room-lifecycle.md`.
- Keep the service focused and operationally simple.

## Proposed starting direction

The user selected **Nuxt + Vue** for the web frontend. Use hybrid rendering: pre-render public SEO pages such as the home page, Puzzle landing page, rules, and privacy page; keep live room gameplay client-rendered and connected directly to the .NET API/realtime endpoint. Keep business rules and authoritative room state in .NET; do not make Nuxt server routes a second application backend. Prefer build-time generation for stable pages to limit runtime CPU on the single server. Nuxt runtime/deployment details remain to be decided.

The user selected a **modular monolith**: one ASP.NET Core deployment/process with explicit `Rooms`, `Puzzle`, and `Realtime` modules. Keep room membership and authoritative puzzle rules in their domain modules; the selected realtime transport will call application services and publish room-scoped events. Use in-process module contracts/events initially. Do not split these into separately deployed microservices for the first release. Revisit extraction only when measured load, separate release needs, or team ownership justify it.

Keep module dependencies one-way and explicit so a later extraction remains possible: modules should not reach into each other's persistence or internal classes. PostgreSQL + EF Core and durable room/puzzle recovery are selected in ADR 0003.

Within the .NET host, use these logical layers:

- **API/Presentation:** HTTP endpoints, SignalR hubs, request/response mapping, and the composition root.
- **Core/Application:** room and puzzle use cases, orchestration, and ports/interfaces for persistence or file storage.
- **Domain:** room and puzzle entities, invariants, geometry, and game rules. No dependency on ASP.NET Core, EF Core, SignalR, or Infrastructure.
- **Infrastructure:** EF Core/PostgreSQL implementation, uploaded-image storage, and other external adapters.

Expected dependency direction: `API -> Core/Application -> Domain`, while `Infrastructure -> Core/Application + Domain`. API wires Infrastructure implementations through dependency injection; domain/application code does not depend on concrete Infrastructure. Use `Application` as the project name if a separate `Core` project would make the term ambiguous. Keep this logical separation lightweight; separate projects should enforce useful boundaries rather than merely create more files.

SEO should be built into initial page structure: semantic server-visible HTML, unique page titles and descriptions, canonical URLs, sitemap/robots metadata, and social sharing metadata. Dynamic room URLs are excluded from indexing with `noindex` metadata and an `X-Robots-Tag` response header; they are not blocked in `robots.txt`, so crawlers can see the exclusion.

For the three initial locales, use `@nuxtjs/i18n`. Its official documentation supports localized routes, lazy-loaded locale messages, and locale-aware SEO metadata such as `<html lang>`, `hreflang`, OpenGraph locale, and canonical links.

The user has selected `/tr`, `/en`, and `/es` public routes, with `/` choosing a supported browser language and falling back to English. Live room invite URLs use `/room/{code}` for English, `/oda/{code}` for Turkish, and `/sala/{code}` for Spanish, so a shared invite sets the room language. Room pages must be `noindex` per the user's SEO direction.

## Decisions to make before implementation

1. **Client and server stack:** Nuxt 4 + Vue and ASP.NET Core are selected. Nuxt module/rendering details and the API shape remain to be decided.
2. **Backend shape:** modular monolith is selected; module contracts and boundaries can be refined as features are implemented.
3. **Room/game state lifetime:** refresh/reconnect and application-server restart recovery are required. PostgreSQL-backed persistence with in-memory live state is selected. The user's room expiry, disconnected-seat hold, and ownership handoff timing/target/return behavior are recorded in ADR 0007.
4. **Realtime transport:** ASP.NET Core SignalR is selected. Message shape and connection/security configuration remain to be designed. The room seat grace is 30 minutes in multi-member rooms and 1 hour for a lone-member room.
5. **Puzzle data model:** puzzle image/source, board dimensions and piece count, solution coordinates, and how server validation works.
6. **Room entry:** guest nickname or generated guest label; public/private room behavior; room-code expiry and capacity.
7. **Puzzle setup rules:** exact piece-count min/max and increments; whether image upload remains capped at 20 MB; supported file formats and resize/crop behavior; defaults for geometry and outlines.
8. **First-release collaboration features:** image upload, text chat, voice chat, and report/complaint flow are accepted. Public-room discovery and appearance/sound settings remain open.
9. **Persistence:** PostgreSQL + EF Core and restart recovery are selected. Define schema/migrations and align chat retention with room expiry during implementation.
10. **Hosting and operations:** user requirement: production user data must be stored in Türkiye. Application server is planned there, but hosting provider and deployment process are not yet verified; storage/CDN/proxy/TURN/log/backup and operational access regions must be confirmed before release. Define logging, backups, and scaling triggers.
11. **Capacity profile:** WebRTC peer-to-peer mesh is selected for voice in rooms capped at 8 people; SignalR relays signaling only. Production TURN deployment/provider and data region, expected proportion of the 1,000 concurrent players using voice, puzzle/chat event rate and reconnect bursts, candidate server CPU/memory/storage/network, and performance objectives remain to be measured or selected.
12. **Localization:** locale routing and fallback behavior are accepted. Decide the source language for UI copy and review translation quality as pages are written.
13. **Legal/data operations:** operator will be established in Türkiye and the primary market is Türkiye; the controller's exact legal name/contact and any additional target countries remain open. Confirm the operator's Law 5651 role and final traffic-record field matrix with counsel; the current implementation stores API/SignalR traffic logs in PostgreSQL for 730 days and is not yet applied to live v1. Data regions/processors, guest data request verification, room/chat/upload deletion periods, VERBİS and GDPR applicability remain open. See `docs/legal/data-inventory.md`.
14. **Analytics:** `vue-gtag` is enabled in the production Compose configuration, but loads only after explicit opt-in. Room views use a redacted route template and remain noindex. Google may process consented data outside Türkiye; see `docs/decisions/0009-seo-analytics.md`, `docs/decisions/0010-turkiye-data-residency.md`, and `docs/legal/data-inventory.md`.

## Starting recommendation for discussion

Keep the first version as one deployable backend with a clear room/game module and one web client. Use durable room/puzzle checkpoints for accepted state changes and snapshots for joining/reconnecting; keep transient drag coordinates in memory. Add distributed coordination only when deployment needs multiple backend instances.

For the 1,000-connection target, keep room/game state bounded, send compact state changes rather than full-board payloads for every move, and avoid broadcasting drag coordinates at raw pointer frequency. The user selected ASP.NET Core SignalR for room, chat, and voice signaling traffic. Microsoft documents WebSockets as SignalR's preferred transport, notes that persistent connections consume TCP and memory resources, and describes Redis or Azure SignalR as scale-out mechanisms for multi-server deployments. The single-server target does not need those scale-out services by default, but it does need a workload-based capacity test. See [SignalR hosting and scaling](https://learn.microsoft.com/en-us/aspnet/core/signalr/scale?view=aspnetcore-10.0) and [SignalR overview](https://learn.microsoft.com/en-us/aspnet/core/signalr).
