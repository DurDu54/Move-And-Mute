# Initial project structure

## Current scaffold

```text
apps/
  web/                         Web client boundary
backend/
  src/
    MoveAndMute.Api/           HTTP/realtime presentation + composition root
    MoveAndMute.Application/   Use cases and ports
    MoveAndMute.Domain/        Room and puzzle rules
    MoveAndMute.Infrastructure/ Persistence and external adapters
contracts/
  http/                        Future HTTP contract source
  realtime/                    Future realtime message contracts
ops/                           Deployment and operational procedures
docs/
  architecture/
  decisions/
  legal/
  product/
```

The source directories are intentionally grouped as a **modular monolith**, not as deployable services. Initial feature folders (`Rooms`, `Puzzle`, `Chat`, `Reports`, and `Voice`) are seeded inside Application; add Domain folders only when they contain actual business rules. Do not create a project for every small concern.

The ASP.NET Core modular-monolith layers, Nuxt + Vue web client, PostgreSQL + EF Core persistence, and SignalR realtime transport are selected. Public pages will be prerendered and the room client-rendered. The initial version baseline is .NET 10 / EF Core 10, Nuxt 4.6.2, and Node 24 LTS. Hosting provider and detailed API/event contracts remain open.

## Boundary rules

- Keep room/puzzle invariants in Domain; keep application workflows and persistence ports in Application.
- Keep EF Core/linq2db and database-specific implementation in Infrastructure only after that choice is made.
- Keep SignalR/WebSocket-specific details at the API/Infrastructure edge; Application should use transport-neutral behavior where practical.
- Keep contracts separate from Vue components so a future mobile client can consume them.
- Give persisted user data an explicit purpose, retention/deletion rule, and access boundary as described in `docs/legal/data-inventory.md`.
- Keep deployment and observability single-host-first until measurements justify more infrastructure.
