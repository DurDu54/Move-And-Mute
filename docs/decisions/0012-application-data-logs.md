# ADR 0012: Persist application logs in PostgreSQL

- Status: Accepted
- Date: 2026-10-27
- Decision owner: User

## Decision

- Mirror API `ILogger` events at Information level and above into PostgreSQL's `data_logs` table. Keep the normal console provider for container diagnostics.
- Persist timestamp, level, category, event ID, rendered message, and exception text. Do not persist structured scopes or state because they can contain request payloads, guest tokens, or other sensitive values.
- Enqueue logs in a bounded in-memory queue and write in small batches so logging does not block room actions. If the database is unavailable, log persistence must not recursively invoke `ILogger`; the container console remains the fallback.
- Retain application diagnostic logs for 90 days and delete expired rows in bounded batches every six hours. Traffic access records remain separate in `traffic_access_logs` with their own retention policy.

## Consequences

- Database logs can be queried alongside application data without relying only on Docker's rotated log files.
- Logs can be lost if the database remains unavailable long enough to fill the bounded queue or if a batch cannot be persisted. Docker console logs remain available as a separate fallback.
- Exception text and rendered log messages can still contain values explicitly written by application code; callers must not include secrets or full request payloads in log messages.
