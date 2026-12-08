# Move & Mute

Move & Mute is a guest-first multiplayer puzzle game for the web. Create a room, choose a puzzle, and invite friends with a room link or code. No accounts or sign-up are needed.

The interface is available in Turkish, English, and Spanish. The first release focuses on Puzzle and supports desktop and mobile browsers.

## Screenshots

These screenshots were captured from the local app with disposable demo data.

<p align="center">
  <a href="docs/screenshots/home-en.png"><img src="docs/screenshots/home-en.png" alt="Move & Mute home screen with guest room creation and puzzle preview" width="49%" /></a>
  <a href="docs/screenshots/create-room-en.png"><img src="docs/screenshots/create-room-en.png" alt="Puzzle room setup with image, geometry, piece count, and visibility options" width="49%" /></a>
</p>

<p align="center">
  <a href="docs/screenshots/puzzle-room-en.png"><img src="docs/screenshots/puzzle-room-en.png" alt="A local demo puzzle room with the shared board, piece tray, chat, and voice controls" width="100%" /></a>
</p>

## What is included

- Guest-only public or private rooms with invite links and room codes.
- Shared puzzles with Alpine lake, Quiet coast, and Garden path images, plus image upload.
- Six piece geometries: Classic jigsaw, Triangles, Quadrilaterals, Pentagons, Hexagons, and Shattered glass.
- 48, 96, 192, and 384 piece puzzles with optional placement guides.
- Server-owned room and puzzle state persisted in PostgreSQL, with live room updates over SignalR.
- Room chat and WebRTC voice signaling and controls.
- Turkish, English, and Spanish interface locales.

## Development status

The project is under active development. Puzzle is the first-release game; Ludo is out of scope until Puzzle is verified end to end on desktop and mobile. Production TURN reachability and two-browser voice media, report submission, full desktop/mobile gameplay regression, and the 1,000-player single-server load target have not yet been verified. The 1,000-player figure is a target, not a measured capacity claim.

## Technology

| Area | Technology |
| --- | --- |
| Web client | Nuxt 4, Vue 3, TypeScript |
| API | ASP.NET Core 10 modular monolith |
| Database | PostgreSQL with EF Core 10 |
| Realtime | SignalR |
| Local services | Docker Compose |
| Production deployment | GitHub Actions, GHCR, Docker Compose, Nginx |

The backend is one deployable application organized into API, Application, Domain, and Infrastructure projects. The server validates puzzle actions and owns the accepted room and puzzle state; clients render the approved state and send player actions.

## Run locally

### Requirements

- Node.js 24.15 or newer in the 24.x line.
- .NET 10 SDK.
- Docker with the Compose plugin.

### 1. Start PostgreSQL

From the repository root:

```sh
cp .env.example .env
docker compose --env-file .env -f ops/compose.yaml up -d postgres
```

The local database is bound to `127.0.0.1:5434`. The example credentials are for local development only. If you change `MOVEANDMUTE_DB_PASSWORD` in `.env`, use the same value in the API connection string below.

### 2. Apply migrations and run the API

In a terminal from the repository root:

```sh
cd backend
dotnet tool restore
export ConnectionStrings__MoveAndMute='Host=127.0.0.1;Port=5434;Database=moveandmute;Username=moveandmute;Password=moveandmute-local-dev-only'
export Cors__AllowedOrigins__0='http://127.0.0.1:3000'
dotnet ef database update --project src/MoveAndMute.Infrastructure --startup-project src/MoveAndMute.Api
dotnet run --project src/MoveAndMute.Api --urls http://127.0.0.1:5228
```

Keep this terminal running while you use the web client.

### 3. Run the web client

In a second terminal from the repository root:

```sh
cd apps/web
npm ci
NUXT_PUBLIC_API_BASE=http://127.0.0.1:5228 npm run dev -- --host 127.0.0.1
```

Open [http://127.0.0.1:3000](http://127.0.0.1:3000). Stop the API and web processes with `Ctrl+C`; stop the local database with:

```sh
docker compose --env-file .env -f ops/compose.yaml down
```

For local voice relay setup and deployment guidance, see [`ops/README.md`](ops/README.md) and [`ops/deployment/README.md`](ops/deployment/README.md).

## Repository layout

```text
apps/web/      Nuxt and Vue client
backend/       ASP.NET Core API, application, domain, and infrastructure
contracts/     HTTP and realtime contract notes
docs/          Product, architecture, privacy, and decision records
ops/           Local and production operations
```

Useful project notes:

- [Puzzle room product baseline](docs/product/puzzle-room.md)
- [Architecture decisions](docs/decisions/)
- [Open architecture decisions](docs/architecture/open-decisions.md)
- [Data inventory and retention](docs/legal/data-inventory.md)

## License

No license file has been added yet.
