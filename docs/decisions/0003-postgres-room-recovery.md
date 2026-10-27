# ADR 0003: PostgreSQL persistence and room recovery

- Status: Accepted
- Date: 2026-10-27
- Decision owners: User

## Context

The room and puzzle state is server-authoritative. A guest must be able to refresh the room page or reconnect after a short network interruption and continue from the latest accepted state. The user also chose to preserve active rooms and puzzle progress across an application-server restart. The product has no accounts, so recovery must use a bounded guest session rather than a registered identity.

## Decision

- Use PostgreSQL with EF Core for durable application data.
- Persist active room and puzzle state for the room lifetime. Keep active state in memory for the realtime hot path, but durably commit accepted puzzle placements and room changes so a restarted process can restore the latest state.
- For a completed drop, validate on the server, persist the accepted state/version atomically, and only then broadcast the accepted event. If persistence fails, do not tell clients the move was committed.
- Do not persist every transient drag coordinate. Drag previews and leases are temporary; if interrupted by refresh, disconnect, or process restart, reconcile the piece to its last durable accepted position.
- On refresh/reconnect, validate the guest's opaque session cookie, reattach the same room member, and return a current server snapshot/version. Apply the accepted room-specific disconnect and expiration policy in ADR 0007.
- Persist the guest session token only as a server-verifiable hash/HMAC; never put the secret in the room URL or trust browser-stored puzzle state.
- Expire rooms and all associated room-scoped data/assets under the accepted inactivity policy in ADR 0007 and cleanup rules from `docs/legal/data-inventory.md`.

## Consequences

- A browser refresh and a backend restart recover to the last committed placement; an in-progress drag is intentionally canceled.
- A connected player's live state can be served from memory while PostgreSQL provides durability and restart recovery.
- Each accepted placement requires a durable write before broadcast. This is a bounded rate compared with pointer movement, but throughput must be included in representative load measurements.
- If the guest clears browser data or loses the session cookie, automatic identity recovery is not guaranteed. A separate recovery code would be a product decision and is not included here.
- PostgreSQL backups, restore, migration, retention, and deletion operations must be designed along with the schema.
- Persist membership connection/seat reservation and room ownership transfer timestamps only as needed to enforce the selected room lifecycle; do not duplicate them into a separate audit log without a documented need.
