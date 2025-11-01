# Repository Guidelines

## Project Structure & Module Organization
Root holds orchestration files (`docker-compose.yml`, `.env.example`, `Makefile`) and service folders: `api/` (.NET 8 orchestrator), `frontend/` (Vite React UI), `jobmock/` (FastAPI mock), `infra/` (database + smoke tests), optional `worker/`. Place EF migrations under `api/src/JobConnect.Api/Persistence/Migrations/`, data/sql helpers in `infra/`, UI assets in `frontend/src/assets/`.

## Build, Test, and Development Commands
`docker compose up --build` launches everything; wait for health checks before hitting http://localhost:8080. Makefile mirrors common flows (`make up`, `make down`, `make logs`, `make build`, `make reseed`, `make test`). For service-only work use `dotnet watch run` (`api/`), `npm run dev` (`frontend/`), and `uvicorn app:app --reload` (`jobmock/`).

## Coding Style & Naming Conventions
Use 4-space indentation and PascalCase types in C#, PascalCase component files with camelCase hooks in React, and snake_case modules in FastAPI. DTO classes end with `Dto`; EF entities use singular nouns. Run formatters before committing: `dotnet format`, `npm run lint` (ESLint + Prettier), and `ruff format && ruff check jobmock/`.

## Testing Guidelines
Gate releases with `docker compose run --rm tester /infra/test/smoke.sh`. Layer unit suites via `dotnet test`, `npm run test`, and `python -m pytest`. Name tests `{ClassName}Tests.cs`, `ComponentName.test.tsx`, `test_*.py`. Publish coverage artifacts under `infra/reports/` and fail CI on smoke or critical regressions.

## Commit & Pull Request Guidelines
Use Conventional Commits (`feat:`, `fix:`, `chore:`) and keep diffs scoped to one service when possible. PRs must show summary, linked issue, proof of `docker compose up --build` + smoke run, and UI evidence when visuals change. Request reviewers covering the touched stack.

## Environment & Configuration
Copy `.env.example` to `.env` for overrides and keep credentials out of git. Change ports and secrets through env vars, never hardcode in compose. `db_data` persists Postgres; prune with `docker volume rm jobconnect_db_data` only when a reseed is expected. Increase Docker resources or `docker system prune` if health checks loop.

## Progress Log & Next Actions
**Completed:** scaffolded monorepo, added compose/Makefile wiring, implemented .NET API with JWT + seeded data, created FastAPI JobMock, shipped Vite UI, wired infra init + smoke script, documented contributor practices.  
**Pending:** obtain Docker daemon access to run `docker compose up --build`, restore NuGet/npm/pip packages online, execute `docker compose run --rm tester ./smoke.sh`, and capture evidence for future PR descriptions.
**Latest:** Compose build failed because JWT packages were missing; added `Microsoft.AspNetCore.Authentication.JwtBearer` and `System.IdentityModel.Tokens.Jwt` references to `JobConnect.Api.csproj`. Re-run publish/build once NuGet access is available inside Docker. Subsequent attempt blocked by host Docker daemon permissions (`connect: operation not permitted`); requires elevated access on host to continue.
