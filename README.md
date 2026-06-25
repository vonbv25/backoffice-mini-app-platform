# Backoffice Mini-App Platform

This repository contains the initial monorepo scaffold for a backoffice mini-app platform inspired by Infor OS.

The platform is intended to centralize backoffice applications for business units. Admins install mini-apps into the platform shell, and mini-apps can expose widgets that users place into personal or shared workspaces.

## Monorepo Layout

- `apps/platform-shell` - React, TypeScript, and Vite platform shell placeholder.
- `services/Platform.Api` - ASP.NET Core API for platform-owned capabilities.
- `services/Platform.Worker` - Background worker placeholder for platform consumers and projections.
- `services/Procurement.Api` - ASP.NET Core API placeholder for the first sample mini-app.
- `miniapps/procurement-web` - Procurement mini-app frontend placeholder.
- `building-blocks/Platform.Contracts` - Shared contracts placeholder.
- `building-blocks/Platform.Auth` - Shared authentication and authorization building blocks placeholder.
- `building-blocks/Platform.Kafka` - Shared Kafka building blocks placeholder.
- `database/platform` - Platform database assets placeholder.
- `database/procurement` - Procurement database assets placeholder.
- `deploy` - Deployment assets placeholder.
- `docs` - Project documentation placeholder.

Business logic, API endpoints, database schemas, Kafka contracts, authentication behavior, and frontend implementation are intentionally not implemented yet.

## Local Infrastructure

Docker Desktop must be running before starting the local infrastructure stack.

Create a local environment file:

```powershell
Copy-Item .env.example .env
```

Start PostgreSQL and Kafka:

```powershell
docker compose --env-file .env -f deploy/docker-compose.yml up -d
```

View container status:

```powershell
docker compose --env-file .env -f deploy/docker-compose.yml ps
```

Stop the infrastructure stack:

```powershell
docker compose --env-file .env -f deploy/docker-compose.yml down
```

Kafka UI is available at `http://localhost:8080` unless `KAFKA_UI_PORT` is changed in `.env`.

Default local connection values:

- Platform PostgreSQL: `localhost:5432`, database `platform`, user `platform`.
- Procurement PostgreSQL: `localhost:5433`, database `procurement`, user `procurement`.
- Kafka bootstrap server: `localhost:9092`.

## Platform Shell

The platform shell is a React, TypeScript, and Vite app in `apps/platform-shell`.

Install frontend dependencies:

```powershell
cd apps/platform-shell
npm install
```

Create a local frontend environment file:

```powershell
Copy-Item .env.example .env
```

Start the development server:

```powershell
npm run dev
```

Open `http://127.0.0.1:5173`. The shell reads `VITE_PLATFORM_API_BASE_URL` from `apps/platform-shell/.env`; the default points to `http://localhost:54317`.

## Procurement Web

The procurement mini-app frontend is a React, TypeScript, and Vite app in `miniapps/procurement-web`.

Install frontend dependencies:

```powershell
cd miniapps/procurement-web
npm install
```

Create a local frontend environment file:

```powershell
Copy-Item .env.example .env
```

Start the development server:

```powershell
npm run dev
```

Open `http://127.0.0.1:5174`. The mini-app reads `VITE_PROCUREMENT_API_BASE_URL` from `miniapps/procurement-web/.env`; the default points to `http://localhost:54319`.

## Micro-Frontend Development

The current micro-frontend setup is static dev-time federation. The procurement mini-app exposes a remote module, and the platform shell loads that module directly from a configured remote entry URL. Full app registry installation, manifest validation, app token handling, and widget federation are intentionally not implemented yet.

Start the services in this order for local micro-frontend development:

1. Start `Procurement.Api` if API health checks are needed.

   ```powershell
   dotnet run --project services/Procurement.Api/Procurement.Api.csproj
   ```

2. Start the procurement remote module.

   ```powershell
   cd miniapps/procurement-web
   npm run dev
   ```

3. Start the platform shell host.

   ```powershell
   cd apps/platform-shell
   npm run dev
   ```

4. Open `http://127.0.0.1:5173/apps/procurement`.

The shell reads `VITE_PROCUREMENT_REMOTE_ENTRY_URL` from `apps/platform-shell/.env`; the default remote entry is `http://127.0.0.1:5174/remoteEntry.js`.
