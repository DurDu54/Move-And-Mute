# Move & Mute

Web-first, guest-only multiplayer puzzle project. Puzzle is the only first-release game; the backend owns room and puzzle state. User uploads, room chat, voice chat, and a report flow are included in the first-release scope.

## Workspace layout

- `apps/web/` — Nuxt + Vue web client source boundary; public pages are planned for prerendering and live gameplay for client rendering.
- `backend/` — .NET modular-monolith source boundary, organized into API, Application, Domain, and Infrastructure responsibilities.
- `contracts/` — client-facing HTTP and realtime contract definitions, reusable later by a mobile client.
- `ops/` — deployment, observability, and backup configuration/documentation.
- `docs/` — product, architecture, privacy, and future decision records.

Accepted starting choices are Nuxt + Vue, an ASP.NET Core modular monolith, PostgreSQL + EF Core with durable room/puzzle recovery, and SignalR. The initial framework/runtime baseline is Nuxt 4.6.2, Node 24 LTS, and .NET 10. This is the first executable scaffold; hosting provider and detailed API/realtime contracts remain open. See `docs/architecture/project-structure.md`, `docs/architecture/open-decisions.md`, and `docs/decisions/`.

Public pages use `/tr`, `/en`, and `/es`; `/` chooses a supported browser language and falls back to English. Room invite paths encode their language without a language-code prefix: `/room/{code}` (English), `/oda/{code}` (Turkish), and `/sala/{code}` (Spanish).

Current transitive Node dependency findings are tracked in `docs/security/dependency-risks.md`; do not expose the development server publicly.
