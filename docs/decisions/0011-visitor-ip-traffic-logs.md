# ADR 0011: Visitor IP and traffic-log retention

- Status: Accepted
- Date: 2026-10-27
- Decision owner: User

## Context

The user requires visitor IP addresses and the minimum traffic context to be retained, including the real visitor IP when requests pass through Cloudflare. The product has guest rooms and no account sign-in; this is an access/traffic log, not an account-login audit.

The user requested at least two years and initially proposed indefinite storage. 5651 Article 5 defines a one-to-two-year retention window for a hosting provider's traffic information. Personal-data storage must also be limited to a documented purpose and period.

## Decision

- Retain origin access records for exactly two years (730 days), then delete them automatically. Do not keep them indefinitely or rely on manual cleanup.
- Record the verified client IP, timestamp, host/service, destination port, HTTP method, response status, response bytes, request duration, request ID, the guest-cookie token's SHA-256 hash (never the raw cookie), and the current room nickname when available. Do not record full URLs/query strings, request bodies, chat, user-agent, or referrer in this traffic log.
- When an HTTPS request comes from an address in Cloudflare's official IP ranges, Nginx may use `CF-Connecting-IP` as the visitor IP. A header from a non-Cloudflare peer is ignored; direct requests use their TCP peer address.
- Update Cloudflare IP ranges weekly from Cloudflare's official endpoints, validate them, and only replace the active Nginx trust configuration after `nginx -t` succeeds.
- Store application traffic records in PostgreSQL's `traffic_access_logs` table on the Türkiye VDS; delete records older than 730 days in bounded batches every 15 minutes. Restrict database and table access to the application and explicitly authorized operators.
- Treat Cloudflare's own proxy and traffic-metadata processing as a separate recipient/data flow; origin IP logging does not guarantee Cloudflare's own logs are stored in Türkiye.

## Consequences

- The API writes privacy-minimized HTTP API and SignalR handshake records to PostgreSQL. Nginx access logging is disabled in the supplied site configuration; application exceptions do not include request paths that may contain room codes.
- Legal review must confirm the operator's exact 5651 role, the current required traffic-field matrix, and whether this two-year policy applies to the service.
- Production data residency is not verified until the VDS, backup destination, Cloudflare terms/settings, logs, and any TURN provider are confirmed.
