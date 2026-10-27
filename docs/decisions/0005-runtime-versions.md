# ADR 0005: Initial runtime and framework versions

- Status: Accepted for the initial scaffold
- Date: 2026-10-27
- Decision owners: Project implementation baseline

## Context

The workspace has .NET SDK 10.0.101 and Node.js 25.8.2 installed. The initial project needs a supported .NET target and a Nuxt-supported Node line. Nuxt 4.6.2 does not support Node 25; Node 25 has reached end-of-life.

## Decision

- Target `.NET 10` and EF Core 10. Use a `global.json` SDK baseline of 10.0.100 with latest-patch roll-forward.
- Use `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 and EF Core Design 10.0.13 in the initial solution.
- Use Nuxt 4.6.2 + Vue and Node.js 24.22.1 LTS for the initial web scaffold.
- Pin direct dependency versions and commit lockfiles. Upgrade to supported patch versions as part of maintenance.

## Rationale and consequences

- .NET 10 and EF Core 10 are LTS lines; .NET 10 is supported through November 2028.
- Node 24 is an active LTS line and satisfies Nuxt 4.6.2's engine range. Do not use the host's Node 25 for this project.
- Nuxt and .NET versions are independent, with backend APIs/contracts separating the clients.
- These versions form the initial baseline, not a promise to freeze dependencies. Keep security patches current.
