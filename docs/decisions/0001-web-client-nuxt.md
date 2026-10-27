# ADR 0001: Nuxt + Vue web client

- Status: Accepted
- Date: 2026-10-27
- Decision owners: User

## Context

Move & Mute needs public pages that search engines can read and live puzzle rooms with highly interactive client-side rendering. The user has prior Vue experience and wants SEO to be designed in from the start. A native mobile client may be considered later, so backend contracts must not be coupled to Vue components.

## Decision

Use **Nuxt 4 + Vue** for the web client. The initial scaffold pins Nuxt 4.6.2. Pre-render stable public/information pages for SEO. Render live `/room/{code}` gameplay on the client and connect it directly to the ASP.NET Core backend. Keep product rules and authoritative game state in .NET; Nuxt server routes must not become a second business backend.

Public/information routes include their locale in the URL. Room invite routes use a translated segment without a language code: `/room/{code}` (English), `/oda/{code}` (Turkish), or `/sala/{code}` (Spanish). The invite path determines the room interface language.

## Consequences

- Page metadata, semantic HTML, canonical URLs, localized public routes, and sitemap behavior can be designed at the start.
- Public pages can be built/prerendered without requiring the single app server to render every SEO request.
- The room UI must handle client-only APIs and reconnection explicitly; it cannot assume server-rendered room state.
- Patch updates within the selected Nuxt major, rendering configuration, module choices, deployment adapter, and API/realtime contract remain implementation decisions.
- A future mobile client consumes backend contracts rather than sharing Vue UI code.
