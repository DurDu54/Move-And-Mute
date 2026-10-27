# Operations

Deployment and operations remain single-host-first for the 1,000-player target. Keep environment-specific configuration and operational procedures here once the hosting provider and deployment method are selected.

Plan separate documentation/configuration for deployment, monitoring/logging, backups and restore, and data deletion. The application server is planned for Türkiye; verify the regions used by object storage, CDN, TURN, logs, and backups independently.

## Local PostgreSQL

The development database is isolated from other local projects and binds only to `127.0.0.1:5434`.

```sh
cp .env.example .env
docker compose --env-file .env -f ops/compose.yaml up -d
cd backend
dotnet tool restore
ConnectionStrings__MoveAndMute='Host=127.0.0.1;Port=5434;Database=moveandmute;Username=moveandmute;Password=moveandmute-local-dev-only' dotnet ef database update --project src/MoveAndMute.Infrastructure --startup-project src/MoveAndMute.Api
ConnectionStrings__MoveAndMute='Host=127.0.0.1;Port=5434;Database=moveandmute;Username=moveandmute;Password=moveandmute-local-dev-only' dotnet run --project src/MoveAndMute.Api --urls http://127.0.0.1:5228
```

Use the password in `.env` in both connection strings if it differs from the example. These credentials and this database are for local development only; production secrets must come from the deployment secret store. The database volume persists between container restarts. Stop the service with `docker compose --env-file .env -f ops/compose.yaml down`; remove the local database volume only when its data is no longer needed.

## Voice relay configuration

Voice signaling uses SignalR and audio uses WebRTC peer connections. The `voice` Compose profile provides a local coturn service for development; it is loopback-only, maps the fixed `172.31.0.10` container relay address to `127.0.0.1`, uses a restricted relay port range, and is not a public deployment configuration.

Start it with:

```sh
docker compose --env-file .env -f ops/compose.yaml --profile voice up -d postgres coturn
```

Configure the API process with the same secret used by coturn:

```sh
set -a
. ./.env
set +a
export Voice__Turn__Urls__0='turn:127.0.0.1:3478?transport=udp'
export Voice__Turn__Urls__1='turn:127.0.0.1:3478?transport=tcp'
export Voice__Turn__SharedSecret="$MOVEANDMUTE_TURN_SHARED_SECRET"
```

Then start the API as usual. The server issues four-hour coturn REST credentials only to room members requesting ICE configuration; long-lived TURN credentials are never sent to the browser. `Voice__IceServers` can also contain operator-controlled STUN entries. The development TURN URL and `127.0.0.1` external address work only for clients on the same machine. The Compose service reserves `172.31.0.10` inside a dedicated local Docker network and advertises it as loopback for host-browser testing. To use a phone on the LAN or real internet clients, deploy TURN separately with a reachable host address, matching advertised/external IP, public UDP/TCP listener and relay port firewall rules, DNS, and—if using `turns:`—a TLS certificate. Use a unique secret from the deployment secret store; do not use `.env.example` values outside local development.

For production, deploy coturn on an operator-controlled public endpoint and set `Voice__Turn__Urls__0` and additional URLs plus `Voice__Turn__SharedSecret` in the API's secret store. The shared secret must match coturn's `static-auth-secret`. Do not expose coturn's admin CLI. Validate relay-region/privacy disclosures, network egress, expected media bandwidth, relay-port capacity, and abuse/rate limits before release. Peer-to-peer audio can expose participants' network addresses; TURN changes the media path and introduces a processor whose region and retention/connection logs must be reviewed. The application does not record audio. TURN is not required for clients whose direct WebRTC candidates connect, but it is needed for reliable connectivity across restrictive NATs/firewalls.
