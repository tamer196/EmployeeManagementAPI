# Employee Management API

A small, production-shaped REST API for employees and projects: **.NET 10**, ASP.NET Core controllers, EF Core on **SQL Server**, structured JSON logs, health checks, an OpenAPI contract and a published container image. All sample data is invented.

* **API docs (Redoc):** <https://tamer196.github.io/EmployeeManagementAPI/> (also served by the running API at `/openapi/v1.json` and `/openapi/v1.yaml`)
* **Live demo of the front end:** <https://tamer196.github.io/employee-managment/>
* **Image:** `ghcr.io/tamer196/employeemanagementapi` (tags `sha-<short>` and `latest`)

## Run it with one command

Requirements: Docker with Compose.

```bash
cp .env.example .env      # local placeholders; change the password for anything but a throw-away stack
docker compose up --build
```

SQL Server starts first; the API waits until it is healthy, applies the EF Core migrations and inserts the sample data **once** (36 employees in 8 departments, 10 projects). Restarting does not duplicate anything.

| What | URL (default ports) |
|---|---|
| API | <http://localhost:3031/api/employees> |
| OpenAPI document | <http://localhost:3031/openapi/v1.yaml> (or `.json`) |
| Liveness | <http://localhost:3031/health/live> |
| Readiness (database) | <http://localhost:3031/health> (alias `/health/ready`) |

Stop it with `docker compose down` (add `-v` to delete the database volume).

> The database is published on `127.0.0.1` only, and the compose stack signs in as `sa` for simplicity. Do not expose this stack to a network as it is.

## Configuration (environment only)

Nothing is configured in files that ship with the image. The API refuses to start without a connection string.

| Variable | Purpose | Default in `compose.yaml` |
|---|---|---|
| `ConnectionStrings__Default` | SQL Server connection string (**required**) | built from `MSSQL_*` below |
| `Cors__AllowedOrigins` | Comma-separated browser origins allowed by CORS; none when empty | `CORS_ALLOWED_ORIGINS` |
| `Database__MigrateOnStart` | Apply EF Core migrations at start (retries while the database starts) | `true` |
| `Seed__SampleData` | Insert the invented sample data when the database is empty | `true` (the image default is off) |
| `Database__StartupAttempts` | Attempts (exponential back-off) to reach the database at start | `8` |
| `ASPNETCORE_HTTP_PORTS` | Port inside the container | `8080` |

The compose files read these from `.env` (see [`.env.example`](.env.example)): `MSSQL_SA_PASSWORD`, `MSSQL_DB`, `API_PORT` (3031), `DB_PORT` (3032), `CORS_ALLOWED_ORIGINS`, `MIGRATE_ON_START`, `SEED_SAMPLE_DATA`. Host ports are parameters, so several copies can run side by side.

## Endpoints (contract v2)

Routes are lower-case. The contract is [`docs/api/openapi.yaml`](docs/api/openapi.yaml) (`info.version` 2.0.0, ids are integers).

| Method and path | Success | Errors |
|---|---|---|
| `GET /api/employees` | 200 `{ items, page, pageSize, totalCount }` | 400 bad paging or sort field |
| `GET /api/employees/{id}` | 200 employee with their projects | 404 |
| `POST /api/employees` | **201** + `Location`, the employee | 400 · 409 duplicate email |
| `PUT /api/employees/{id}` | 200 (replaces every field; assignments are kept) | 400 · 404 · 409 |
| `DELETE /api/employees/{id}` | 204; **the employee's assignments are deleted with them** (the projects stay) | 404 |
| `GET /api/projects` | 200 `{ items, page, pageSize, totalCount }` | 400 |
| `GET /api/projects/{id}` | 200 | 404 |
| `POST /api/projects` | **201** + `Location`, the project | 400 |
| `PUT /api/projects/{id}` | 200 (members are kept) | 400 · 404 |
| `DELETE /api/projects/{id}` | 204; **the project's assignments are deleted with it** (the employees stay) | 404 |
| `POST /api/projects/{id}/assignments` body `{ "employeeIds": [1, 2] }` | 204, idempotent; 1 to 100 ids, duplicates ignored | 400 · 404 unknown project or any unknown employee (the message lists the ids; **nothing is changed**) |
| `DELETE /api/projects/{id}/assignments/{employeeId}` | 204, idempotent | 404 unknown project or employee |
| `GET /health/live`, `/health/ready`, `/health` | Operational endpoints for Docker, **not part of the API contract**; `/health` and `/health/ready` return `503` when the database is down | |

**Lists** take `page` (1-based, default 1), `pageSize` (default 20, 1 to 100), `sort` and `q`:

* `q` is a case-insensitive "contains" search on employee `name`, `email` and `position`, and on project `projectName`, `projectDescription` and `projectManager`.
* `sort` is a comma-separated list of fields, `-` for descending (`sort=department,-name`). Employees: `name` (default), `email`, `position`, `department`. Projects: `projectName` (default), `projectStatus`, `projectManager`. The id is always the last tie-breaker, so pages are stable.
* Employees also take `department` (exact) and `projectId` (the members of that project); projects take `status` (exact).
* Example: `GET /api/employees?q=ann&department=Engineering&sort=name&page=2&pageSize=20`.

Emails are unique (compared ignoring case); a duplicate on create or update returns **409**. A project's members are `GET /api/employees?projectId={id}`; an employee's projects are in `projects` of the employee.

Errors are [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) `application/problem+json` (`400` validation with an `errors` map per field, `404`, `409`, `500` without internals). The contract test fails when the file differs from what the app serves. To update it after an intentional change: `UPDATE_CONTRACT=1 dotnet test --solution EmployeeManagementAPI.slnx`.

> **Upgrading from v1:** the legacy routes (`/api/Employees`, `POST /api/Employees/assignEmployeesOnProjects`) and bare-array lists are gone; migration `UniqueEmployeeEmail` adds the unique index on `Employee.Email` and fails if existing rows contain duplicate emails.

## Tests, lint and CI

Everything runs in Docker, against a real SQL Server:

```bash
docker compose -f compose.test.yaml up --build --abort-on-container-exit --exit-code-from tests
docker compose -f compose.test.yaml down -v
```

That restores, checks formatting (`dotnet format --verify-no-changes`), builds with warnings as errors (NuGet audit included) and runs the unit and integration tests. Without the compose file, `dotnet test --solution EmployeeManagementAPI.slnx` starts SQL Server itself with Testcontainers (needs a Docker daemon), which is what CI does.

GitHub Actions (`.github/workflows/ci.yml`) on every pull request: **Services (.NET)** (restore, format, build, tests + coverage), **Security scan** (Trivy: dependencies, secrets with custom .NET rules, misconfiguration, and the built image) and **API docs site** (Redoc, self-hosted). On `master`, the docs are deployed to GitHub Pages and the image is published to GHCR: pushed once as `sha-<short>`, scanned by digest, and only then is `latest` moved to it.

## Layout

```
EmployeeManagementAPI/          ASP.NET Core host: controllers, health, logging, OpenAPI
EmployeeManagement.DataAccess/  EF Core DbContext, migrations, repositories, sample-data seeder
EmployeeManagement.Models/      entities and DTOs
tests/EmployeeManagement.Tests/ unit, integration (SQL Server) and OpenAPI contract tests
docs/api/openapi.yaml           the committed API contract
docs-site/                      Redoc page assembled by CI
```

Pull requests follow the template in `.github/pull_request_template.md`. Never commit `.env` or credentials.
