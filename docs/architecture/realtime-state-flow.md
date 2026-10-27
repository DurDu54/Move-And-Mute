# Realtime state flow

Status: first implementation slice recorded. SignalR and PostgreSQL + EF Core are accepted. The event flow below is implemented on the backend; tuning values remain subject to play and load measurements.

## Separate rendering from authority

The browser draws pixels and animates the interface. The server owns the accepted game facts: room membership, piece positions, placed/unplaced state, turn/round state, and ordering/version of accepted actions.

The browser may render a move immediately for responsiveness. It still sends the action to the server, and reconciles to the server's accepted event or rejection. A local optimistic preview is not authoritative game state.

## Puzzle move flow

1. A guest selects a piece. The client immediately previews the drag so it feels responsive.
2. The client sends `BeginPieceDrag(pieceIndex)`. The server confirms connected room membership and an unplaced piece, then grants an in-process drag lease. A connection may control one piece at a time.
3. While the pointer/finger moves, the client sends `UpdatePieceDrag(pieceIndex, operationId, x, y, isOnBoard)`. The server relays at most 20 preview updates/second to the other connections in that room; clients should coalesce pointer events to the latest position.
4. Each preview carries a server-generated sequence. Other clients interpolate between received positions. Preview coordinates and leases are transient RAM state and are not written to PostgreSQL.
5. On release, the client sends `EndPieceDrag(pieceIndex, operationId, x, y, isOnBoard)`. The server validates the lease and room membership, applies snap/placement rules, writes the accepted piece state and puzzle version, then broadcasts only the accepted piece delta. A completed puzzle gets a separate completion event.
6. If the lease expires or the server rejects an update, clients reconcile to the server's last accepted position. On join or reconnect, the server sends one room snapshot containing current piece states and version. Normal moves send only deltas.

Remote players see movement during the drag, before release. Initial protective values are a 10-second drag lease, at least 50 ms between preview updates, and at most 10 accepted drops/second per guest. These values need play/load tuning. An interrupted drag restores the last durable accepted position. The backend keeps accepted positions and placement decisions server-side.

## Refresh and reconnect recovery

An accidental page refresh must not create a new guest or reset the puzzle. The recommended recovery flow is:

1. Give each guest a random, opaque session token in a `Secure`, `HttpOnly`, appropriately `SameSite` cookie. Store only a server-verifiable hash/HMAC of the token; do not put it in the room URL or browser local storage.
2. On load of `/room/{code}`, `/oda/{code}`, or `/sala/{code}`, the client reconnects with the guest-session cookie. The invite URL selects English, Turkish, or Spanish for the room interface; the server validates the guest session and room membership, attaches the new transport connection to the existing member, and returns the latest authoritative room/puzzle snapshot plus its monotonically increasing puzzle version.
3. Treat the snapshot as truth. Never restore piece positions from client storage or accept a client-supplied board snapshot. If the client supplies its last seen version, the server may send deltas when available; otherwise it sends a full snapshot.
4. Make disconnect handling tolerant of refresh: keep the member slot for a short reconnect grace period rather than immediately recording a permanent leave. If the same guest returns during the grace period, replace the old transport connection instead of adding a duplicate player.
5. If refresh interrupts a drag, expire that drag lease and return the piece to its last server-accepted position. Do not persist or replay every transient drag coordinate.

This recovers from a browser refresh, a temporary network drop, and an application-server restart. PostgreSQL stores accepted puzzle state; process memory stores drag leases/previews. More app instances will require a shared realtime backplane and distributed lease coordination. Chat, reports, and uploaded assets have separate retention rules in `docs/legal/data-inventory.md`.

The guest cookie is the recovery capability for an account-free product. If the user clears site data, uses another browser, or loses that cookie, automatic identity recovery is not guaranteed; recovery beyond that would require a separate guest recovery code or another explicitly designed mechanism.

Example final command (illustrative only):

```json
{
  "operationId": "client-generated-id",
  "pieceId": "piece-17",
  "x": 0.42,
  "y": 0.68
}
```

Normalized coordinates keep the protocol independent of each browser's pixel size. The server returns the accepted coordinates and monotonically increasing room version.

## Drawing-game analogy

For a Gartic-like drawing feature, each browser renders the canvas. A player sends compact vector operations rather than a new screenshot for every brush movement:

- `StrokeStarted`: color, width, initial point, stroke ID.
- `StrokeChunk`: a bounded batch of points for that stroke.
- `StrokeEnded`: finalizes the stroke.

The server checks who may draw, point bounds, payload size, and update rate; orders and relays accepted events only to clients in that room. Other browsers render the same strokes locally. The server can retain an operation log or a raster/vector snapshot so a reconnecting player can catch up. Persisting completed drawings is a separate product decision.

This describes a common event-based design, not a claim about Gartic's private implementation.

## Images versus game state

- A puzzle image is uploaded or selected once, resized/validated once, and then fetched as an asset. It is not transmitted again for each move.
- Piece geometry and solution metadata define how the board is divided and what counts as a correct placement. The server uses this definition to validate accepted placements.
- During play, events carry small IDs, coordinates, and state changes. Clients render the image and pieces from their local asset data.
- A full snapshot is useful when a guest joins or reconnects; sending it on every move wastes bandwidth.

For this casual product, the image itself may be visible to players and isn't a security boundary. If hiding the complete solution image is a requirement, that changes image processing and delivery design and needs an explicit decision.

## Room-scoped fanout and capacity

Use a server-managed realtime group per room; do not broadcast puzzle events to all 1,000 connected guests. ASP.NET Core SignalR supports sending to groups, and WebSockets is its preferred transport when available. MessagePack may reduce message size, but should be measured before enabling or optimizing around it. See [SignalR overview](https://learn.microsoft.com/en-us/aspnet/core/signalr) and [SignalR hubs](https://learn.microsoft.com/en-us/aspnet/core/signalr/hubs?view=aspnetcore-10.0).

The first implementation keeps durable accepted state in PostgreSQL and transient drag leases/previews in process memory. The initial single-server target needs no distributed lease store. More app instances require a shared realtime backplane and distributed lease coordination. Voice media has been confirmed for the first release and needs a separate bandwidth and relay design included in capacity measurements.
