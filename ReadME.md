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
If the API is later containerized on the same Compose network, use host
`postgres-api` and port `5432` instead.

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