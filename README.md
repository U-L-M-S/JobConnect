# JobConnect

Monorepo for the JobConnect sample stack:

- **API** – ASP.NET Core 9.0 orchestrator (`api/`)
- **Frontend** – React + Vite UI (`frontend/`)
- **JobMock** – FastAPI mock integration service (`jobmock/`)
- **Infra** – database seed + smoke tests (`infra/`)

## Quick Start

1. **Clone & env**
   ```bash
   git clone https://github.com/<your-org>/JobConnect.git
   cd JobConnect
   cp .env.example .env
   ```
2. **Launch everything**
   ```bash
   docker compose up --build
   ```
   Wait for the health checks to report healthy; the first compose run can take a minute while dependencies restore.
3. **Access the app**
   - Frontend: <http://localhost:8080>
   - Dummy credentials: `demo` / `demo123!`
4. **Run smoke tests (optional)**
   ```bash
   docker compose run --rm tester /workspace/smoke.sh
   ```
5. **Shut down**
   ```bash
   docker compose down
   ```

## Services & Ports

| Service   | Port | Description                            |
|-----------|------|----------------------------------------|
| db        | 5432 | PostgreSQL 15 with seeded demo data    |
| api       | 8081 | ASP.NET Core backend with JWT auth     |
| jobmock   | 8082 | FastAPI mock for external leases API   |
| frontend  | 8080 | React/Vite UI served via `vite preview`|
| tester    | —    | Scratch container for smoke.sh script  |

## Environment Variables

All services read values from `.env`. Defaults (matching `.env.example`):

| Variable        | Default                     | Usage                                 |
|-----------------|----------------------------|---------------------------------------|
| `FRONTEND_PORT` | `8080`                     | Host port for the Vite preview server |
| `API_PORT`      | `8081`                     | Host port for ASP.NET API             |
| `JOBMOCK_PORT`  | `8082`                     | Host port for JobMock                 |
| `POSTGRES_DB`   | `jobconnect`               | Database name                         |
| `POSTGRES_USER` | `jobuser`                  | Database username                     |
| `POSTGRES_PASSWORD` | `jobpass`             | Database password                     |
| `POSTGRES_PORT` | `5432`                     | Host Postgres port mapping            |
| `JWT_ISSUER`    | `jobconnect`               | JWT issuer                            |
| `JWT_AUDIENCE`  | `jobconnect-clients`       | JWT audience                          |
| `JWT_KEY`       | `supersecret_dev_key_change_me` | Symmetric signing key           |
| `JOBMOCK_API_KEY` | `mock_key_123`          | Header key for JobMock requests       |
| `SYNC_CRON`     | `*/30 * * * *`             | Sync service frequency (cron format)  |

> Keep the dummy credentials (`demo` / `demo123!`) for local development. All secrets stay in `.env`; never hard-code overrides into compose files.

## Development Shortcuts

- **API**: `cd api && dotnet watch run`
- **Frontend**: `cd frontend && npm install && npm run dev`
- **JobMock**: `cd jobmock && uvicorn app:app --reload --host 0.0.0.0 --port 8082`
- **Database reset**: `docker volume rm jobconnect_db_data` (wipes the Postgres volume)
- **Makefile** mirrors common flows: `make up`, `make down`, `make logs`, `make build`, `make reseed`, `make test`

Before opening a PR, run:
```bash
docker compose run --rm tester /workspace/smoke.sh
```
and capture a UI screenshot if the frontend changed.
