# Client contracts

Keep versioned HTTP and realtime contracts outside the web client so future desktop, mobile-browser, and native clients use the same server-owned behavior.

- `http/` — API contract source, such as OpenAPI, after endpoint decisions.
- `realtime/` — messages/events for room snapshots, accepted puzzle actions, live drag, chat, presence, and voice signaling after transport decisions.

Do not treat client-provided puzzle state as authoritative. Avoid including raw secrets or unnecessary personal data in contract examples.
