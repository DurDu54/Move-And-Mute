# Web client

The client boundary is kept separate from the .NET backend so a future native mobile client can reuse the HTTP/realtime contracts. Nuxt 4.6.2 + Vue is selected. Public pages will use prerendering for SEO while the room stays client-rendered. Use Node 24 LTS (`.nvmrc`) for Nuxt; Node 25 is unsupported by this Nuxt release.

Suggested responsibilities:

- `app/pages/` — public pages and `/room/{code}` entry point.
- `app/components/` — shared layout and feature UI, grouped by product area.
- `app/composables/` — reusable client behavior and API/realtime integration.
- `app/locales/` — Turkish, English, and Spanish UI catalogs; do not translate user-generated content.
- `app/assets/` — source styles and static assets.

Do not add a second business backend here. Room and puzzle rules remain authoritative in ASP.NET Core. Public/info pages use locale-prefixed URLs; room URLs do not contain a locale segment.

Logo/icon sources, localized mobile-install manifests, installation behavior, and
verification limits are documented in [brand and installation](../../docs/design/brand-and-installation.md).
