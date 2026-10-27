# Single-server production deployment

The production flow builds images in GitHub Actions, pushes them to GHCR, then connects to the server as `deploy` to pull the images, apply EF Core migrations, and restart the containers. The source checkout and build tools are not installed on the server. The server keeps only this Compose file, its private `.env`, Docker images, and PostgreSQL data.

The production Compose file is `ops/compose.production.yaml`. It runs PostgreSQL without a public port, binds the API and Nuxt web server to loopback ports `5228` and `3000`, and persists PostgreSQL in a named Docker volume. Nginx routes `www.moveandmute.com` to those two local services.

## Prepare the server once

Create `/opt/moveandmute` and make it writable by `deploy`. Copy `ops/compose.production.yaml` to `/opt/moveandmute/compose.production.yaml` and `ops/deployment/production.env.example` to `/opt/moveandmute/.env`. The Compose file is deployment configuration, not application source.

Edit `/opt/moveandmute/.env` and replace `MOVEANDMUTE_DB_PASSWORD` with a long random alphanumeric secret. Protect the file with `chmod 600`. Do not commit the production `.env` or send it to GitHub Actions.

If the GHCR packages are private, authenticate Docker once as `deploy` using a GitHub token that can read packages. Keep the token out of shell history and do not add it to the Compose file. The existing `deploy` account must be able to run Docker Compose without `sudo`.

## GitHub repository setup

Add these Actions secrets to the repository:

| Secret | Value |
| --- | --- |
| `DEPLOY_HOST` | VDS IP address or SSH hostname |
| `DEPLOY_USER` | `deploy` |
| `DEPLOY_SSH_KEY` | Private key whose public key is authorized for `deploy` on the VDS |
| `DEPLOY_KNOWN_HOSTS` | Verified SSH host-key line for the VDS |

GitHub Actions uses the repository-scoped `GITHUB_TOKEN` to publish the three images. The deploy job runs after pushes to `main` and can also be started manually on `main`. It sets the image tag to the full commit SHA, then runs `docker compose pull`, starts PostgreSQL, applies migrations, and updates the API and web containers. It does not copy application source to the server.

If this repository's default branch is not `main`, update the workflow branch filter and deploy condition before enabling it.

## Nginx and DNS cutover

The current Nginx configuration sends both `test.moveandmute.com` and `www.moveandmute.com` to the existing PartyGame service on `127.0.0.1:8080`. For the v2 cutover, change the active site to serve only `www.moveandmute.com` and route:

- `/api/` and `/hubs/` to `http://127.0.0.1:5228`
- all other paths to `http://127.0.0.1:3000`

For `/hubs/`, enable HTTP/1.1 WebSocket upgrade headers and forward the original host and scheme. Keep the API path unchanged in `proxy_pass` so `/api/...` and `/hubs/...` reach ASP.NET Core as-is. Keep HTTPS enabled and make sure the certificate covers `www.moveandmute.com`. After removing `test.moveandmute.com`, reissue/renew the certificate for `www.moveandmute.com` alone; do not leave the old hostname as a required certificate SAN if its DNS record is removed.

After updating DNS and Nginx, run `nginx -t` and reload Nginx. Keep ports `3000`, `5228`, `5432`, and SSH private to the server; public web traffic should enter through `80/443`. If production voice is enabled later, configure coturn separately and open only its selected listener and relay ports.

## First deployment and rollback

The workflow expects the directory and Compose file above to exist before it runs. Once the GHCR packages and Actions secrets are ready, push to `main` or run the workflow manually. The deployment uses commit-specific image tags. To roll back, rerun the workflow for the previous commit after confirming its images remain in GHCR; review any database migration compatibility before doing so.

Back up PostgreSQL before the first production migration and schedule encrypted off-server backups with a restore procedure. The named Docker volume protects against container replacement, not VDS loss.
