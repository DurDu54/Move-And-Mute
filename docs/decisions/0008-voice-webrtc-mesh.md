# ADR 0008: Room voice uses WebRTC audio mesh

- Status: Accepted
- Date: 2026-10-27
- Deciders: Product owner

## Context

The product has no accounts and rooms have a maximum capacity of eight. The room host must approve voice entry, remove players from voice, and remove players from the room. Voice should remain controllable when its panel is collapsed. The user explicitly selected WebRTC after being told that TURN may be required.

## Decision

- Use SignalR only for room-authorized voice approval and WebRTC signaling (SDP and ICE). Audio media travels peer-to-peer; no audio recording or transcription is added.
- Use a full audio mesh for the current room limit of eight. Microphones start off and are requested from the browser only after the player turns theirs on. Speaker mute is local to each client.
- Only a connected room owner may approve/reject voice requests, remove a player from voice, approve a kicked player's rejoin request, or kick a player from the room. A voice-kicked player must request and receive approval again.
- Kicked guest sessions remain blocked from direct rejoin. Re-entry is pending until the room owner approves or rejects it. Identification is tied to the same opaque guest session cookie; an accountless service cannot reliably recognize the same person in a new browser/session.
- TURN URLs and shared secret are deployment configuration. The server issues four-hour coturn REST credentials; long-lived TURN credentials are not sent to the browser.

## Consequences

- Mesh setup is simple and avoids an SFU for small rooms, but each participant has a peer connection to every other voice participant. Reassess if room capacity or measured client/network load grows.
- Direct WebRTC connections can expose participants' network addresses to one another. TURN relay configuration and its data region must be included in the privacy/legal review. Production voice requires an operational TURN service; ICE server configuration is empty by default.
- Voice membership is persisted as room-scoped state; offers, answers, ICE candidates, and audio are not persisted.
