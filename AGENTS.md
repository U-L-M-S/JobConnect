# Repository Guidelines

## Project Structure & Module Organization
Refer to `prompt.md` for the target monorepo layout. Root hosts orchestration files (`docker-compose.yml`, `.env.example`, `Makefile`) plus service folders: `api/` (.NET 8 orchestration API), `frontend/` (Vite React UI), `jobmock/` (FastAPI mock JobRad), `infra/` (database bootstrap, smoke tests), and optional `worker/` for background sync. Keep EF Core migrations under `api/src/JobConnect.Api/Persistence/Migrations/`, seed SQL in `infra/`, and UI assets in `frontend/src/assets/`.

## Build, Test, and Development Commands
`docker compose up --build` brings up the full stack; confirm health checks before visiting http://localhost:8080. Mirror those flows in the Makefile (`make up`, `make down`, `make logs`, `make build`, `make reseed`, `make test`). For focused iteration, run `dotnet restore && dotnet watch run` inside `api/`, `npm install && npm run dev` inside `frontend/`, and `pip install -r requirements.txt && uvicorn app:app --reload` inside `jobmock/`.

## Coding Style & Naming Conventions
Use 4-space indentation and PascalCase types in C#, PascalCase component files with camelCase hooks in React, and snake_case modules in FastAPI. DTO classes end with `Dto`; EF entities use singular nouns. Run formatters before committing: `dotnet format`, `npm run lint` (ESLint + Prettier), and `ruff format && ruff check jobmock/`.

## Testing Guidelines
`infra/test/smoke.sh` is the release gate; execute it via `docker compose run --rm tester /infra/test/smoke.sh`. Add module-level suites: `dotnet test` for the API, `npm run test` (Vitest) for the UI, and `python -m pytest` for the mock service. Structure test names as `{ClassName}Tests.cs`, `ComponentName.test.tsx`, and `test_*.py`. Publish coverage summaries to `infra/reports/` and block merges on smoke or critical test failures.

## Commit & Pull Request Guidelines
Git history currently holds a single `init commit`; align new work to Conventional Commits (`feat:`, `fix:`, `chore:`) and keep changes scoped to one service when practical. PRs should include a concise summary, linked issue, confirmation of `docker compose up --build` plus smoke-test output, and UI screenshots or GIFs for visual updates. Request at least one reviewer familiar with any service you modify.

## Environment & Configuration
Copy `.env.example` to `.env` for local overrides and avoid committing secrets. Adjust ports and credentials through env vars rather than editing compose files. `db_data` stores Postgres state; remove it with `docker volume rm jobconnect_db_data` only after coordinating with the team. If containers restart repeatedly, raise Docker CPU/RAM limits or run `docker system prune` to reclaim space.
