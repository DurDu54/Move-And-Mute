# ADR 0010: Türkiye-only user data residency

- Status: Accepted; Google Analytics and Cloudflare traffic metadata are explicit user-approved exceptions
- Date: 2026-10-27
- Decision owner: User

## Context

The production product is operated from Türkiye and primarily targets users in Türkiye. The user clarified that user information must be stored in Türkiye, not abroad. The previously accepted GA4 plan conflicts with this requirement: Google says regional collection forwards measurement data to Analytics processing servers and does not promise Türkiye-only storage.

On 2026-10-27, a public request to `www.moveandmute.com` was observed to return Cloudflare's `cf-ray` header ending in `SOF`. Cloudflare documents that this suffix identifies the processing data center. The live v1 route therefore currently passes through Cloudflare's Sofia point of presence; this observation does not establish the origin database's data region. The user subsequently confirmed Cloudflare must remain in use.

## Decision

- Store production user data only in Türkiye. This requirement covers application databases, uploads, logs, backups, CDN/proxy services, TURN and other infrastructure that receives user data.
- The user explicitly directed that Google Analytics be enabled in production despite the Türkiye-only data requirement, and clarified that room visits should be measured while room URLs stay out of search results. `vue-gtag` loads only after explicit opt-in; the production environment flag defaults on. Send room routes with a generic path and title, never the invite code or room name.
- Google Analytics cannot guarantee Türkiye-only processing. Treat this as a user-approved exception to Türkiye-only storage for Analytics data and disclose possible processing outside Türkiye. A user's analytics opt-in does not itself establish a valid KVKK mechanism for recurring international transfers.
- Keep Cloudflare in the HTTP(S) path. Configure Regional Services for Türkiye if the account's entitlement permits it. Cloudflare documents that Customer Metadata Boundary supports EU/US log storage only, not Türkiye, and that without a boundary Customer Logs may be stored globally. Do not claim the user's Türkiye-only storage requirement is met until Cloudflare's contract/settings resolve that limitation.
- On 2026-10-27, the user explicitly accepted that Cloudflare traffic logs/metadata may be processed or stored outside Türkiye, confirmed Cloudflare will remain in the request path, and stated that Regional Services has already been configured. Treat this as a narrow exception for Cloudflare traffic metadata; it does not change the Türkiye location requirement for the application database, uploads, backups, application logs, or TURN. Do not describe the Cloudflare logs as Türkiye-only or imply that this user decision itself establishes a legal transfer mechanism.
- Verify each production provider's actual storage, backup, support-access, and subprocessors' regions before release. A Türkiye-hosted application server alone does not prove the requirement is met.
- Send `private, no-store` for room pages and API/SignalR responses to prevent intermediary response-body caching. This does not localize edge processing or Cloudflare request metadata/logs.
- Keep the production deployment job disabled until the above checks are recorded; enable it only through the repository variable `MOVEANDMUTE_DATA_RESIDENCY_CONFIRMED=true` after verification.

## Consequences

- No Analytics data is collected from a visitor until explicit opt-in. Once the visitor opts in, Google may process Analytics data outside Türkiye.
- Hosting provider, upload storage, CDN/proxy, logs, backups, TURN, and their operational access/data paths remain pre-release verification items.
- Cloudflare remains in the request path. Regional Services may localize TLS termination to Türkiye as configured. Cloudflare traffic metadata may be processed/stored outside Türkiye under the user's explicit exception; disclose this flow and do not claim it is localized to Türkiye.
- The final privacy notice must identify the legal data controller and accurately describe verified providers and data flows.
