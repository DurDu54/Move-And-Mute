# ADR 0007: Room disconnection, seat reservation, and ownership handoff

- Status: Accepted
- Date: 2026-10-27
- Decision owners: User

## Context

Move & Mute has no accounts, but a guest must be able to return after a refresh or a short interruption. Keeping every empty room and every disconnected seat for the same duration wastes room capacity and does not match how a lone-player room differs from a social room. Multi-member rooms also need a clear owner handoff when the current owner leaves.

## Decision

- In a room with exactly one member, preserve the room and guest's recoverable seat for up to 1 hour after the member disconnects or leaves.
- In a room with more than one member, reserve a disconnected member's seat for up to 30 minutes. The room owner may remove that disconnected member sooner, which releases the seat. Other accepted room members and puzzle state remain durable for the room's lifetime.
- If the room owner leaves or disconnects, start a 5-minute handoff grace period. If the owner has not returned by the end of that period, transfer ownership to the currently connected member who has been in the room longest. If no other member is connected at the deadline, keep the handoff pending until a member reconnects or joins.
- A former owner who returns after ownership has transferred rejoins as a regular member and does not automatically reclaim ownership.
- Keep these durations as room-application lifecycle rules. They do not define legal/security traffic-log retention, and they do not extend the retention of chat, uploaded files, or reports beyond each documented purpose.
- On room expiration, enqueue room, membership, puzzle, chat, and uploaded assets for their documented deletion lifecycle.

## Consequences

- Membership needs persisted connection/disconnection and seat-reservation timestamps so a server restart does not reset the grace periods.
- Room ownership and its pending/complete handoff state must also survive server restart.
- Ownership target selection and former-owner return behavior are now decided. The implementation must use a deterministic joined-time ordering and preserve the original owner as a regular member after a late return.
- Product UI needs an owner control to remove a disconnected player and should explain that ownership moves to the longest-standing connected member after the grace period; a returning former owner remains a regular member.
- Cleanup workers must use the room lifecycle state and cascade or queue associated assets without copying room contents into unrelated logs.
