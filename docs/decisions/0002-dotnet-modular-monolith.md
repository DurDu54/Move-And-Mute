# ADR 0002: ASP.NET Core modular monolith

- Status: Accepted
- Date: 2026-10-27
- Decision owners: User

## Context

The first release is a casual Puzzle product with a single-host target of 1,000 simultaneous connected players. The user prefers .NET and wants a maintainable structure that can grow toward future clients without creating unnecessary operations work.

## Decision

Build the backend as one ASP.NET Core deployable modular monolith, with logical boundaries for `Rooms`, `Puzzle`, `Realtime`, and the confirmed collaboration features. Use the layers:

- API/Presentation: HTTP and realtime transport, mapping, composition root.
- Application: use cases, orchestration, ports/interfaces.
- Domain: room and puzzle rules, invariants, geometry.
- Infrastructure: database, upload storage, realtime and other external adapters.

Dependencies point inward. Keep Domain independent of ASP.NET Core, EF Core, transport, and Infrastructure. Keep separate modules from reaching into one another's internal persistence. Do not create independently deployed microservices for the first release.

## Consequences

- One deployment and process keeps initial hosting and operations simple.
- In-process boundaries leave a path to extract a module if independent scaling or ownership later justifies the cost.
- A single process is a failure boundary; durable room/puzzle persistence is captured separately in ADR 0003.
- Module boundaries and contracts should be reviewed as actual use cases emerge; avoid adding projects for trivial concerns.
