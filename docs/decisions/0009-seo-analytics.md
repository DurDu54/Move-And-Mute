# ADR 0009: Public SEO, room indexing, and Google Analytics

- Status: Accepted; Analytics integration enabled in production behind explicit consent
- Date: 2026-10-27
- Decision owners: User

## Context

Public pages need locale-aware search metadata and structured data. Live room URLs include invite codes and room names/state, so they should not appear in search results. The user requested Google Analytics measurement ID `G-LF1Z8C7SLC` and approved using the Vue `vue-gtag` package; any room measurement must redact codes, names, and room content.

## Decision

- Public pages are localized at `/tr`, `/en`, and `/es`; provide canonical URLs, reciprocal `hreflang`, localized social metadata, and JSON-LD.
- List public home, help, privacy, and localized room-creation pages in the sitemap. The accepted creation paths are `/en/create-room`, `/tr/oda-olustur`, and `/es/crear-sala`; the code-entry `/join` pages remain noindex.
- Exclude `/room/{code}`, `/oda/{code}`, and `/sala/{code}` from indexing with `noindex` metadata and an `X-Robots-Tag` response header. Keep these paths crawlable so search engines can read the exclusion.
- Serve complete Open Graph and Twitter cards in the first HTML response for all three room invite paths as well as public pages. Room cards use a localized generic invitation and the dedicated 1200×630 brand image; no room lookup, guest session creation, room name, player name, or chat content is needed to generate a preview. Preview URLs omit query strings and preserve the invite path so recipients open the intended room and language.
- Initialize `vue-gtag` with `G-LF1Z8C7SLC` only after opt-in. Track public and room route page views, replacing room codes with a generic `:roomCode` path and title; never send room names, query strings, or messages.
- Enable the integration by default in production. Collection remains disabled for each visitor until explicit opt-in; `MOVEANDMUTE_GOOGLE_ANALYTICS_ENABLED=false` disables the integration completely.
- Resolve the enable flag and public measurement ID from the running Nuxt server at `/analytics-config`, without cookies or caching, before loading the Google tag. Do not use a prerendered HTML snapshot as the authoritative feature flag. The request does not block mounting the game and fails closed. Development remains disabled by default; the production image defaults to enabled.
- Configure sanitized page context before room-route navigation. Disable GA4 Enhanced Measurement events and browser-history page tracking in the Google property so it cannot send raw invite URLs or duplicate the app's page views.
- Document Analytics data use in the data inventory. Localized opt-in controls and product retention settings have since been selected; controller-specific legal review, consent-record sufficiency, Google contract terms, and the international-transfer mechanism remain production release checks.

## Product-owner confirmation (2026-10-27)

- The data controller will be established in Türkiye and the primary user market is Türkiye.
- Analytics runs only after an explicit opt-in. Declining does not limit gameplay, and the preference can be changed later.
- GA4 event/user-level retention is 2 months; the first-party identifier expires after 60 days and is not renewed on visits.
- Google Signals, ad personalization, and User-ID remain disabled.
- The user has explicitly directed that the production integration be enabled despite GA4 not guaranteeing Türkiye-only processing. The page notice discloses possible processing outside Türkiye. Opt-in itself does not establish that regular international transfers meet KVKK requirements; the controller/operator must obtain the applicable contractual/legal basis.
- Consent choice, notice version, and timestamp are stored only in browser `localStorage`. The legal sufficiency of browser-only evidence remains open; no server-side consent record is added.

## Consequences

- The web app adds a Vue analytics dependency and browser-only initialization.
- Locale head metadata needs the production site base URL, overridable with `NUXT_PUBLIC_SITE_URL`.
- Sitemap entries must be maintained when indexable public pages are added or removed.
- Disable all GA4 Enhanced Measurement options and browser-history page tracking before launch; the repository code sends only consented, sanitized page views. Analytics property settings are outside this repository.
- The analytics implementation is not a substitute for an approved privacy notice or consent flow.

## Superseding decision

On 2026-10-27, after the Google tag had been removed due to the Türkiye-only data requirement, the user reaffirmed the original request, asked for room visits to be measured while room URLs remain noindex, and directed that the production integration be turned on despite the residency conflict. The production Compose flag now defaults to true; measurement itself still requires explicit browser opt-in. Room paths are sent as generic templates without invite codes. GA4 may process data outside Türkiye, as disclosed in the privacy text.
