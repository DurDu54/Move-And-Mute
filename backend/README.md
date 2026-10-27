# .NET backend

The backend is a single deployable modular monolith targeting .NET 10. The source projects express dependency boundaries; they are not separate microservices. PostgreSQL + EF Core 10 and SignalR are selected.

- `src/MoveAndMute.Api/` — HTTP endpoints, SignalR hub or selected realtime transport, composition root, and request/response mapping.
- `src/MoveAndMute.Application/` — use cases, validation orchestration, and outbound ports, grouped by feature/module.
- `src/MoveAndMute.Domain/` — room and puzzle entities, geometry, and invariants; independent of ASP.NET Core, EF Core, transport, and storage.
- `src/MoveAndMute.Infrastructure/` — database adapter, uploaded-image storage, logging, and external integrations.

Dependency direction points inward: API calls Application; Application uses Domain; Infrastructure implements Application ports and uses Domain. API is the composition root. PostgreSQL + EF Core are configured in Infrastructure. Schema changes are versioned as EF Core migrations.

The server is authoritative for room and puzzle state. PostgreSQL must retain active room/puzzle checkpoints until room expiry so refresh, reconnect, and backend restart can restore the latest committed position. Follow `docs/legal/data-inventory.md` for persistence lifecycle, access, and deletion requirements. Set `ConnectionStrings__MoveAndMute` through local user-secrets or deployment configuration; do not commit secrets.

## First room lifecycle slice

The API supports guest room creation, joining, refresh/reconnect, retrieving a member-visible snapshot, owner removal of disconnected seats, and SignalR room updates. The guest cookie contains a random bearer token; PostgreSQL stores only its SHA-256 hash. The client should call `POST /api/rooms/{code}/join` on first entry and `POST /api/rooms/{code}/resume` on later visits with the same browser cookie. SignalR `JoinRoom` also resumes an existing member.

Local PostgreSQL, migration, and API setup are documented in [`ops/README.md`](../ops/README.md). That setup uses an isolated database on `127.0.0.1:5434`; do not reuse another project's local database or commit credentials.

Endpoints: `POST /api/rooms` creates a room and puzzle board; `POST /api/rooms/{code}/join` accepts `{ "displayName": "..." }`; `POST /api/rooms/{code}/resume` restores an existing seat; `GET /api/rooms/{code}` gets the room snapshot; `GET /api/rooms/{code}/puzzle` gets the authoritative piece snapshot; `DELETE /api/rooms/{code}/members/{memberId}` removes a disconnected member as owner. The browser must preserve cookies and send credentials for API and SignalR requests.

SignalR hub `/hubs/puzzle-room`: invoke `JoinRoom(code)` for room and puzzle snapshots, then `BeginPieceDrag(pieceIndex)`, `UpdatePieceDrag(pieceIndex, operationId, x, y, isOnBoard)`, and `EndPieceDrag(pieceIndex, operationId, x, y, isOnBoard)`. The server broadcasts `PieceDragStarted`, bounded `PieceDragUpdated`, `PieceDragCanceled`, `PuzzlePieceDropped`, and `PuzzleCompleted` events to that room. Preview coordinates stay in RAM; accepted drops are durable. Piece snapshots include `imageSlot` for client rendering; placement is always validated by the server.

The lifecycle worker runs every five seconds. Room row versions (`xmin`) reject conflicting simultaneous writes with HTTP 409 so clients can reload and retry. Initial capacity is limited to the design presets 2, 3, 4, 5, 6, or 8; piece counts are 48, 96, 192, or 384.
