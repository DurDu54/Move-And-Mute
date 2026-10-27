# Single-server production deployment

The production flow builds images in GitHub Actions, pushes them to GHCR, then connects to the server as `deploy` to pull the images, apply EF Core migrations, and restart the containers. The source checkout and build tools are not installed on the server. The server keeps only this Compose file, its private `.env`, Docker images, and PostgreSQL data.

The production Compose file is `ops/compose.production.yaml`. It runs PostgreSQL without a public port, binds the API and Nuxt web server to loopback ports `5228` and `3000`, and persists PostgreSQL in a named Docker volume. Its `moveandmute-internal` Docker bridge uses gateway `172.30.0.1`; ensure that subnet does not conflict with another VDS network. Nginx routes `www.moveandmute.com` to those two local services. The API accepts forwarded client IP headers only from loopback or this Docker gateway, matching the host Nginx-to-container path.

## Prepare the server once

Create `/opt/moveandmute` and make it writable by `deploy`. Copy `ops/compose.production.yaml` to `/opt/moveandmute/compose.production.yaml` and `ops/deployment/production.env.example` to `/opt/moveandmute/.env`. The Compose file is deployment configuration, not application source.

Edit `/opt/moveandmute/.env` and replace `MOVEANDMUTE_DB_PASSWORD` with a long random alphanumeric secret. Protect the file with `chmod 600`. Do not commit the production `.env` or send it to GitHub Actions.

If the GHCR packages are private, authenticate Docker once as `deploy` using a GitHub token that can read packages. Keep the token out of shell history and do not add it to the Compose file. The existing `deploy` account must be able to run Docker Compose without `sudo`.

## GitHub repository setup

Add these Actions secrets to the repository:

| Secret | Value |
| --- | --- |
| `DEPLOY_HOST` | VDS IP address or SSH hostname |
| `DEPLOY_USER` | `deploy` |
| `DEPLOY_SSH_KEY` | Private key whose public key is authorized for `deploy` on the VDS |
| `DEPLOY_KNOWN_HOSTS` | Verified SSH host-key line for the VDS |

Also add the Actions repository variable `MOVEANDMUTE_DATA_RESIDENCY_CONFIRMED=true` only after the Türkiye VDS, database, upload target, application logs, backups and any active TURN provider have been verified and documented. The user has explicitly accepted Cloudflare traffic metadata as an exception that may be processed/stored outside Türkiye, and reports that Regional Services is configured; do not describe Cloudflare traffic metadata as Türkiye-only. The deploy job stays skipped until this release gate is true; do not set it just to enable a deployment.

GitHub Actions uses the repository-scoped `GITHUB_TOKEN` to publish the three images. The deploy job runs after pushes to `main` and can also be started manually on `main`. It sets the image tag to the full commit SHA, then runs `docker compose pull`, starts PostgreSQL, applies migrations, and updates the API and web containers. It does not copy application source to the server.

If this repository's default branch is not `main`, update the workflow branch filter and deploy condition before enabling it.

## Nginx and DNS cutover

The current Nginx configuration sends both `test.moveandmute.com` and `www.moveandmute.com` to the existing PartyGame service on `127.0.0.1:8080`. For the v2 cutover, change the active site to serve only `www.moveandmute.com` and route:

- `/api/` and `/hubs/` to `http://127.0.0.1:5228`
- all other paths to `http://127.0.0.1:3000`

For `/hubs/`, enable HTTP/1.1 WebSocket upgrade headers and forward the original host and scheme. Keep the API path unchanged in `proxy_pass` so `/api/...` and `/hubs/...` reach ASP.NET Core as-is. Keep HTTPS enabled and make sure the certificate covers `www.moveandmute.com`. After removing `test.moveandmute.com`, reissue/renew the certificate for `www.moveandmute.com` alone; do not leave the old hostname as a required certificate SAN if its DNS record is removed.

Keep Cloudflare as the web proxy, as requested. On 2026-10-27, a public request returned a `cf-ray` suffix `SOF`, showing that the current request was processed at Cloudflare's Sofia point of presence. Before v2 production traffic, configure Cloudflare Regional Services for Türkiye if the account is entitled to it. Cloudflare's current documentation says this is an Enterprise Data Localization Suite feature; its Customer Metadata Boundary only stores logs in the EU or US, not Türkiye. Therefore, the current Cloudflare setup cannot yet be represented as proving that all user-related metadata is stored only in Türkiye. Keep the production deploy gate closed until the account's actual contract/settings establish a compliant data path or the residency requirement is formally revised.

The application now marks room/join pages and API/SignalR responses `private, no-store`, which Cloudflare says it does not cache by default. Check the Cloudflare account for cache rules that override origin headers. This prevents response-body caching; it does not localize Cloudflare request metadata or logs.

## Visitor IP and legal traffic logs

The API stores HTTP API and SignalR handshake traffic records in PostgreSQL's `traffic_access_logs` table. Fields are client IP, UTC timestamp, host/service, destination port, method, response status/bytes, duration, request ID, guest-cookie token SHA-256 hash (never the raw cookie), and the nickname when available. It omits URL/query, request body, chat, user-agent, and referrer. The log is retained for 730 days; the API retention worker deletes expired rows in batches every 15 minutes. The supplied Nginx site config disables Nginx access logs so the same visitor IP is not separately written to a local access-log file.

Install `update-cloudflare-realip.sh` as `/usr/local/sbin/moveandmute-update-cloudflare-realip` and its systemd service/timer under `/etc/systemd/system/`. Run the updater once before loading `nginx-www.conf.example`, then enable its weekly timer. Nginx accepts `CF-Connecting-IP` only from official Cloudflare proxy ranges and passes the normalized address to the API. The API trusts forwarded headers only from loopback or the configured Docker bridge gateway. Keep Cloudflare Pseudo IPv4 set to Off so the original IPv6 address is not replaced with a pseudo IPv4 value.

The PostgreSQL database is not publicly exposed. Keep it on the Türkiye VDS, limit shell/database access to authorized operators, and include the traffic table in Türkiye-only backups with the same two-year deletion lifecycle. Restrict VDS ports 80/443 to Cloudflare's current IP ranges at the host firewall while preserving SSH access; the IP-range updater only configures Nginx trust and does not change firewall rules.

Google Analytics uses `vue-gtag` only after an explicit browser opt-in and tracks public-page and room visits. Room paths are sent as generic `/:roomCode` templates; room codes, names, and messages are never sent. Room URLs remain `noindex`. `MOVEANDMUTE_GOOGLE_ANALYTICS_ENABLED` defaults to `true`, following the user's direction. GA data may be processed outside Türkiye. Disable GA4 Enhanced Measurement and browser-history page tracking in the Google property to prevent duplicate or unsanitized page views. Explicit opt-in is still required before the browser loads the Google script.

The production image also defaults Analytics to enabled. The client fetches only the public enable flag and measurement ID from `/analytics-config` with no cookies and no caching. This frontend settings endpoint belongs to Nuxt (not the `/api/` .NET proxy). It prevents prerendered page HTML from retaining an outdated enable flag; a runtime `NUXT_PUBLIC_GOOGLE_ANALYTICS_ENABLED=false` still disables collection and the consent controls on the next page load. If this configuration request fails, Analytics remains disabled for that visit and the game still mounts normally.

After publishing the fixed web image, synchronize the server's Compose file with `ops/compose.production.yaml`, then pull and recreate `web`; `docker compose restart` alone does not reload image/environment settings. On the server, from `/opt/moveandmute`:

```sh
docker compose -f compose.production.yaml pull web
MOVEANDMUTE_GOOGLE_ANALYTICS_ENABLED=true docker compose -f compose.production.yaml up -d --no-deps --force-recreate web
curl -fsS https://www.moveandmute.com/analytics-config
```

The last command should return `{"enabled":true,"measurementId":"G-LF1Z8C7SLC"}`. Then open a clean browser session, choose “Allow analytics”, and verify the tag with Tag Assistant / GA4 Realtime. A generic Google installation scan that does not interact with the consent controls can still report no tag before permission; no Google script is loaded in that state. `npm run check:analytics` checks runtime overrides plus consent and sanitized page-view behavior locally without sending events to Google.

This is the new v2 application configuration. The live v1 `PartyGame` service remains a separate server configuration; these files do not retroactively create PostgreSQL IP logs on that server. Current live coverage starts only after the v2 migration/deployment and verified Cloudflare-to-Nginx-to-API forwarding are in place.

After updating DNS and Nginx, run `nginx -t` and reload Nginx. Keep ports `3000`, `5228`, `5432`, and SSH private to the server; public web traffic should enter through `80/443`. If production voice is enabled later, configure coturn separately and open only its selected listener and relay ports.

## First deployment and rollback

The workflow expects the directory and Compose file above to exist before it runs. Once the GHCR packages and Actions secrets are ready, push to `main` or run the workflow manually. The deployment uses commit-specific image tags. To roll back, rerun the workflow for the previous commit after confirming its images remain in GHCR; review any database migration compatibility before doing so.

Back up PostgreSQL before the first production migration and schedule encrypted off-server backups with a restore procedure. The named Docker volume protects against container replacement, not VDS loss. The user requires production user data to remain in Türkiye, so the backup destination and its support/access path must also be in Türkiye and verified before storing production data there.

## Türkiye data-residency release check

Before production launch, document and verify the actual country for the VDS, PostgreSQL volume, uploaded files, backups, application/security logs, DNS and any future TURN service. Confirm each provider's contractual storage terms, subprocessors, support access, and restore path. Cloudflare traffic metadata and Google Analytics are user-approved exceptions and may be processed/stored outside Türkiye; disclose those flows and obtain any required legal mechanisms. Do not claim that all user-related metadata stays in Türkiye.
