# WCS Tech Support API

The .NET 9 API uses EF Core code-first mappings for the eight tables in
[Scripts/DataCreator.sql](Scripts/DataCreator.sql), plus a keyless model for
`wcs.vw_current_shuttle_status`.

- Entities: `Backend/TechSupportApi/Entities`
- DTOs and entity-to-DTO mappings: `Backend/TechSupportApi/DTOs`
- DbContext and initial migration: `Backend/TechSupportApi/Data`

## Local PostgreSQL setup

Compose uses `pgvector/pgvector:pg17` because `document_chunks.embedding`
requires pgvector. The image stays on PostgreSQL 17 and preserves the existing
data mount. Run from the repository root:

```powershell
$env:POSTGRES_PASSWORD = "<your existing database password>"
docker compose up -d postgres-api
dotnet tool restore
dotnet user-secrets set "Postgres:Password" "<password from your Compose configuration>" --project .\Backend\TechSupportApi
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project .\Backend\TechSupportApi
dotnet run --project .\Backend\TechSupportApi
```

The API connects to `localhost:5555`, database `warehousesystem`, user `admin`.
Passwords are not stored in API configuration. Outside development, supply
`Postgres__Password` and optionally `ConnectionStrings__WarehouseDatabase`.
The containerized API uses host `postgres-api` and port `5432` on the Compose
network instead.

## Run the API with Docker Compose

From the repository root:

```powershell
$env:POSTGRES_PASSWORD = "<your existing database password>"
docker compose up -d --build
```

- Swagger: `http://localhost:8080/swagger`
- Shuttles: `http://localhost:8080/api/shuttles`
- PostgreSQL for host tools: `localhost:5555`

The API image uses a multi-stage .NET 9 build and runs as a non-root user.
Compose waits for PostgreSQL's health check before starting the API.
This is a local-development configuration: the API runs in Development and
its HTTP port is bound only to localhost. Production requires HTTPS termination
and a production environment; do not expose this development setup publicly.

Supply `POSTGRES_PASSWORD` in your shell or an untracked root `.env` file
(`POSTGRES_PASSWORD=<your existing database password>`). The same value is
passed to both services. Changing this setting does not change the password
inside an already-initialized PostgreSQL data directory.

The existing database data mount is preserved. For a fresh database, apply the
EF migration using the local setup commands above before calling the shuttle
endpoints. Starting the containers does not automatically apply migrations.

```powershell
docker compose logs --tail 50 web-api
docker compose down
```

`docker compose down` stops the services without deleting the bind-mounted
database data.

The initial migration creates the `wcs` schema, the `public.vector` extension,
tables, constraints, indexes, sample locations/shuttles/load types, and the view.
Use migrations **instead of** running the SQL creation script on the same
database. If the SQL tables already exist, baseline the database before
applying migrations; do not delete existing data to resolve a migration conflict.
Migrations are not applied automatically at API startup.

SQL `TIMESTAMP` columns are mapped as `timestamp without time zone`; use
`DateTimeKind.Unspecified` for values written to them. Maintenance dates use
`DateOnly`. Nullable SQL columns remain nullable, including columns with
defaults. DTOs omit navigation properties and represent embeddings as nullable
`float[]` (1536 elements when present).

The view intentionally follows the supplied SQL: it returns **every telemetry
row**, not only the newest row per shuttle. Unique code indexes also enforce the
SQL's uniqueness requirements, without a duplicate nonunique index.

## Shuttle API

In Development, Swagger UI is available at `http://localhost:5033/swagger`
and its OpenAPI document at `/swagger/v1/swagger.json`. Keep Swashbuckle on
version 10.x while this project targets .NET 9; version 11 requires .NET 10+.

| Method | Route | Purpose |
| --- | --- | --- |
| GET | `/api/shuttles` | List shuttle master records |
| GET | `/api/shuttles/{id}` | Get a shuttle |
| POST | `/api/shuttles` | Create; returns 201 with a Location header |
| PUT | `/api/shuttles/{id}` | Replace all editable fields |
| DELETE | `/api/shuttles/{id}` | Delete; returns 204 |
| GET | `/api/shuttles/alarms` | Shuttles and latest telemetry reporting an alarm |

Latest telemetry is selected by `last_position_update` descending, then
`telemetry_id` descending for ties. Null, blank, and case-insensitive `None`
alarm statuses are excluded. A newer clear status removes a historical alarm.
Shuttles without telemetry are not included.

Requests require a nonblank shuttle code (maximum 50 characters); firmware
versions allow 30 characters and battery health must be between 0 and 100.
IDs must be positive. PUT does not change the ID or creation date; omitted
nullable editable fields become null. Duplicate codes and deletion blocked
by telemetry/event foreign keys return 409 Problem Details; missing IDs return
404 and validation errors return 400. No history is cascaded on shuttle deletion.

Examples are in [Shuttles.http](Backend/TechSupportApi/Shuttles.http).
The requested controller is registered alongside the existing weatherforecast
demo to preserve that endpoint. Existing SQL-compatible response DTOs retain
their timezone-free `DateTime` fields.

## AI assistant (Semantic Kernel + pgvector)

The Assistant page (`/chat`) calls `POST /api/chat`. Each question is answered from
live shuttle status, telemetry, alarms and unresolved events (mention a code such
as `SHUTTLE-001` for detail) plus the closest knowledge base chunks found with
pgvector cosine search.

| Method | Route | Purpose |
| --- | --- | --- |
| POST | `/api/chat` | `{ "message": "...", "history": [{ "role": "user", "content": "..." }] }` |
| GET | `/api/knowledge` | List knowledge documents |
| POST | `/api/knowledge` | Add a document (`documentName`, `content`); it is chunked, embedded and stored |
| DELETE | `/api/knowledge/{id}` | Delete a document and its chunks |

`docker compose up -d --build` starts the stack against **Azure AI Foundry** when `.env`
(git-ignored; copy `.env.example`) sets `AI_PROVIDER=AzureFoundry` and
`AZURE_FOUNDRY_API_KEY`. The endpoint and the `Phi-4-mini-instruct` / `text-embedding-3-small`
deployments default in `docker-compose.yml` and can be overridden with `AZURE_FOUNDRY_ENDPOINT`,
`AZURE_FOUNDRY_CHAT_DEPLOYMENT` and `AZURE_FOUNDRY_EMBEDDING_DEPLOYMENT`. With no API key the
app falls back to `DefaultAzureCredential` (managed identity in Azure).

For a free local **Ollama** server instead, remove `AI_PROVIDER` from `.env` and run
`docker compose --profile ollama up -d --build`. The one-shot `ollama-init` job pulls
`llama3.2:3b` (chat) and `nomic-embed-text`
(embeddings), about 2.3 GB on the first run, stored in `.docker-data/ollama`.
Chat returns 503 until the pull finishes (`docker compose logs -f ollama-init`).
Ollama is reached through its OpenAI-compatible `/v1` endpoint.

Provider settings live under `Ai` in `appsettings.json`. To move to Azure OpenAI set
`Ai__Provider=AzureOpenAI` and `Ai__AzureOpenAI__Endpoint`, `__ApiKey`,
`__ChatDeployment`, `__EmbeddingDeployment` (keep the key in user secrets or the
environment). `document_chunks.embedding` is `vector(1536)`: smaller embeddings
(768-dimension `nomic-embed-text`) are zero-padded, which keeps cosine distance
unchanged, and Azure `text-embedding-3-small` is requested at 1536. Vectors from
different embedding models are not comparable, so re-add the documents after
switching provider or model. The vector index is HNSW (migration
`UseHnswVectorIndex`); apply migrations with `dotnet ef database update`.

## Integration tests

Both live in [IntegrationTests/](IntegrationTests) and cover only the shuttle features.

```powershell
# Backend: real API + real EF migrations on a throwaway pgvector/PostgreSQL 17 container (needs Docker)
dotnet test .\IntegrationTests\Backend

# Frontend: Vitest + React Testing Library + MSW (fake API), runs the real app components (needs Node 20.19+)
cd .\IntegrationTests\Frontend
npm install
npm test
```

The backend tests cover the shuttle create/read/update/delete lifecycle (including
the 409 duplicate code and 400 validation paths) and the alarms query. The frontend
tests cover the Shuttles table, the ID/code search and the API-failure message.
The frontend tests import the app from `Frontend/src` and use their own
`node_modules`, so they do not need `Frontend` dependencies installed.

## Validation

```powershell
dotnet build .\Backend\TechSupportApi
dotnet test .\Backend\TechSupportApi.Tests
```

Five unit tests use Moq and Moq.EntityFrameworkCore with mock shuttle data.
Three controller tests check lookup, creation, deletion, and cancellation-token
forwarding. Two service tests check ordered DTO results and full updates,
including missing shuttles. No Docker, PostgreSQL connection, user secrets, or
database creation/deletion is needed.

These mocks do not verify PostgreSQL migrations, constraints, vector search,
or the HTTP middleware/model-validation pipeline.