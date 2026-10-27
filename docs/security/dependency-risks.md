# Dependency risk notes

## Nuxt scaffold audit — 2026-10-27

`npm audit --audit-level=high` reports one high-severity advisory repeated through the dependency tree: `node-forge` `1.4.0`, pulled in by `listhen` → `nitropack` → Nuxt 4.6.2. The [GitHub-reviewed advisory GHSA-86w9-cpqp-85rv](https://github.com/advisories/GHSA-86w9-cpqp-85rv) lists all versions through 1.4.0 as affected and, at review time, no patched npm version. `npm view node-forge version` also returned 1.4.0.

Do not apply `npm audit fix --force`: npm proposes downgrading Nuxt to 4.1.3, which is not a valid security fix. The generated Nuxt `.output/server` package manifest and files do not contain `node-forge` or `listhen`, so the finding is currently in the install/build tooling tree rather than the generated server output. This does not remove the finding from `npm audit`. Keep the local development server bound to localhost and avoid exposing Nuxt development endpoints to untrusted networks. Re-check the upstream advisory and dependency tree before public deployment, and remove this note when a patched upstream package is available and locked.

This note is not a risk acceptance for production deployment.
