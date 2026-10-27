# Analytics runtime settings — 2026-10-28

The live public and room HTML inspected before this fix supplied `googleAnalyticsEnabled:false` despite containing measurement ID `G-LF1Z8C7SLC`. No production deployment or account setting was changed during the investigation.

## Fix and scope

- Production defaults to enabled, including the web Docker image; development stays disabled unless explicitly enabled.
- The client obtains the enable flag and public measurement ID from the running Nuxt server at `/analytics-config`, using no cookies and no cache. A stale prerendered flag is no longer authoritative. The public SEO prerendering and room client rendering are preserved.
- The site mounts while this settings request runs; a failed request leaves Analytics disabled for that visit.
- The Google script loads only after explicit permission. Withdrawal while loading cannot reactivate consent, and granting permission again reuses the existing loader.
- Room codes, queries, names, and messages remain excluded from measurement context; only generic room path templates and titles are used.

## Validation actually performed

- Production Nuxt build passed using the bundled supported Node runtime. The existing client-bundle-size warning remains.
- `npm run check:analytics` passed: HTTP production default, runtime true/false overrides, measurement-ID override/validation, no-store/noindex settings response, and no guest-session creation/data in that response. Actual client composable/plugin source was exercised with controlled Vue reactivity and a stubbed Google loader: unknown/denied consent, permission, room-path sanitization, repeated navigation, withdrawal, withdrawal during loading, re-granting, and runtime disable. These automated checks sent no requests to Google.
- `npm run check:social` passed: nine localized home/create/room responses, root redirect, encoded invite-path escaping, and image delivery.
- In a browser at local production port 3108, with an isolated test measurement ID, the permission notice appeared. Navigating from home to help without choosing preserved the notice and kept Google script count at zero. Choosing “Analitiksiz devam et” removed the notice and still left zero Google scripts. No acceptance was submitted to Google during this browser check.

## Deployment verification still required

Publish and deploy the fixed web image, recreate its container with the current Compose configuration, and verify `/analytics-config` returns enabled=true with the real measurement ID. Use Tag Assistant and explicitly allow Analytics in its opened browser window before checking GA4 Realtime. A generic scanner that never grants permission can still report no Google tag under the agreed basic consent model. Actual Google-account receipt and production deployment were not tested here.
