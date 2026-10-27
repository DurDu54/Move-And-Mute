# ADR 0004: ASP.NET Core SignalR for realtime communication

- Status: Accepted
- Date: 2026-10-27
- Decision owners: User

## Context

Puzzle rooms need room-scoped live drag updates, accepted puzzle moves, chat, presence, reconnect snapshots, and signaling for voice chat. The backend is ASP.NET Core and the first-release operational target is one server.

## Decision

Use ASP.NET Core SignalR as the application realtime transport. Organize connections into server-managed room groups. Use a room snapshot on join/reconnect and compact, versioned events for updates. The server validates membership, actions, rate limits, and accepted puzzle state. Browser clients may animate an optimistic drag but cannot commit game state.

Use WebSockets when available through SignalR's transport negotiation. Do not add Redis or another multi-node backplane for the first single-host release. Voice media itself remains a WebRTC concern; SignalR carries coordination/signaling data, not audio streams.

## Consequences

- The .NET backend can use one realtime contract/channel family for puzzle, chat, presence, and voice signaling.
- Guest connection/reconnection behavior, reconnect grace, cookies, and CORS/origin policy still require implementation decisions.
- The 1,000-player target must include representative room fanout, reconnects, and voice/TURN workload in measurement.
- A multi-node SignalR backplane can be considered only if deployment grows beyond one process/host.
