# ADR 0006: Localized public routes and language-specific room invites

- Status: Accepted
- Date: 2026-10-27
- Decision owners: User

## Context

The website starts with Turkish, English, and Spanish. Public pages need stable, indexable locale-specific URLs. Room invite links should communicate their language without a language-code segment, so a guest opening an invite sees the intended language. The root URL should select a language from the browser and unsupported browser languages should have a predictable fallback.

## Decision

- Use `@nuxtjs/i18n` with the `prefix` strategy so public pages are available under `/tr`, `/en`, and `/es`.
- At `/`, detect the browser's preferred supported language. If none matches, route to English. Do not perform browser-language redirects on non-root pages, so explicit locale links remain stable for search engines and sharing.
- Store the selected public-site locale in the `moveandmute_locale` cookie.
- Use `/room/{code}` for English room invites, `/oda/{code}` for Turkish, and `/sala/{code}` for Spanish. These paths render the same room page; the invite path sets the room UI language, even if the visitor's cookie has a different language. Exclude the room page from Nuxt i18n's locale-prefixed route generation.
- Lazy-load locale messages from `i18n/locales/`.

## Consequences

- Public localized routes can be pre-rendered independently; `/` must remain request-aware for language detection.
- A room invite sets the room language on a fresh browser and after refresh, without relying on a prior language cookie.
- The room language selector must change to the corresponding translated invite path when that control is added.
- Translation completeness, canonical/hreflang metadata, and localized SEO copy must be maintained as public pages are added.
