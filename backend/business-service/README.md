# Business Service

This service is the backend API for raw material checking.

It stores raw material specifications, stores raw material batches, and decides if a batch can be used. A batch can be used only when the found material values match the specification rules.

## What It Does

The service has three main jobs:

- Manage raw material specifications, called RMSS.
- Manage raw material batches, called RMB.
- Check if a batch is liberated, which means it is allowed to be consumed.

When a batch is created or updated, the service compares it with the selected RMSS:

- The material name must match.
- The supplier must match.
- The supplier part code must match.
- If NIR is required, the batch must pass NIR.
- If ID Ion is required, the batch must pass ID Ion.
- If CFO testing is required, the batch CFO value must not be higher than the allowed maximum.

If any rule fails, the batch is not liberated.

Stock can be adjusted by an admin. Stock can be consumed by a normal business user or an admin, but only when the batch is liberated and enough stock is available.

## How It Is Built

The service is a .NET 10 ASP.NET Core Web API.

The code is split into projects:

- `ML_RM_Checker`: the API project. It contains startup code, controllers, JWT auth, OpenAPI, metrics, and middleware.
- `ML_RM_Checker.BLL`: the business layer. It contains DTOs, mappers, services, and business rules.
- `ML_RM_Checker.DAL`: the data layer. It contains EF Core entities, database context, repositories, and migrations.
- `ML_RM_Checker.Tests`: tests for mapper behavior.

The service uses:

- PostgreSQL for storage.
- Entity Framework Core for database access and migrations.
- JWT bearer tokens for authentication.
- Shared auth constants from `backend/auth-service/MyLittleChecker.Shared`.
- OpenTelemetry and Prometheus metrics.
- Scalar/OpenAPI in development.

## Main API Areas

### RMSS

Base route: `/api/RMSS`

RMSS means raw material specification. It is the reference data used to check a batch.

Important endpoints:

- `GET /api/RMSS/GetByFilter`
- `GET /api/RMSS/GetOneById/{id}`
- `POST /api/RMSS/Create_RMSS`
- `PATCH /api/RMSS/Update_RMSS/{id}`
- `DELETE /api/RMSS/Delete_RMSS/{id}`

Only admins can create, update, or delete specifications.

### Raw Material Batches

Base route: `/api/RawMatBatch`

A batch stores the found material values, stock, and liberation status.

Important endpoints:

- `GET /api/RawMatBatch/GetByFilter`
- `GET /api/RawMatBatch/GetById/{id}`
- `POST /api/RawMatBatch/Create_RMB`
- `PATCH /api/RawMatBatch/Update_RMB/{id}`
- `PATCH /api/RawMatBatch/Adjust_RMB/{id}`
- `PATCH /api/RawMatBatch/Consume_RMB/{id}`
- `DELETE /api/RawMatBatch/Delete_RMB/{id}`

Admins can create, update, adjust, and delete batches. Business users and admins can read batches and consume liberated stock.

### Users

Base route: `/api/Users`

`GET /api/Users/me` returns the user id, email, and roles from the validated JWT.

This endpoint is mainly used to check that the business API accepts tokens issued by the auth API.

## Authentication

All useful endpoints require a JWT bearer token.

The token must use the same JWT settings as the auth service:

- `Jwt__Issuer`
- `Jwt__Audience`
- `Jwt__Key`

There are two role levels:

- `User`: can read business data and consume liberated stock.
- `Admin`: can do everything a user can do, plus create, update, adjust, and delete data.

## Database

The service uses PostgreSQL.

The local default connection string is in `ML_RM_Checker/appsettings.json`:

```json
"DefaultConnection": "Host=localhost;Port=5434;Database=mlrmcheckerdb;Username=postgres;Password=postgres"
```

When the app starts, it applies pending EF Core migrations automatically.

In Docker Compose, the database service is named `business-postgres`, and the API connects to it on port `5432` inside the Docker network.

For the Swarm deployment, the service can also build its database connection
from these environment variables:

- `DB_HOST`
- `DB_PORT`
- `DB_NAME`
- `DB_USER`
- `DB_PASSWORD_FILE`

The JWT signing key can be loaded from `JWT_KEY_FILE`. These file-based values
are used with Docker secrets in `docker-compose.swarm.yml`.

## Metrics And API Reference

The service exposes Prometheus metrics through the default Prometheus scraping
endpoint.

When the API runs in `Development`, it also exposes OpenAPI and Scalar API
reference endpoints.

## Run With Docker Compose

From the repository root:

```bash
docker compose up --build business-api
```

The API is exposed at:

```text
http://localhost:8083
```

The compose setup also starts the business PostgreSQL database.

## Build Locally

From this folder:

```bash
dotnet restore ML_RM_Checker/ML_RM_Checker.csproj
dotnet build ML_RM_Checker/ML_RM_Checker.csproj
```

To run the API locally:

```bash
dotnet run --project ML_RM_Checker/ML_RM_Checker.csproj
```

Make sure PostgreSQL is running and reachable with the connection string in `appsettings.json`.

## Run Tests

From this folder:

```bash
dotnet test ML_RM_Checker.Tests/ML_RM_Checker.Tests.csproj
```

The current test project covers mapper behavior for raw material batches,
active specifications, and archived specifications.

## Docker Image

The `Dockerfile` builds the API in two stages:

1. It uses the .NET SDK image to restore and publish the app.
2. It uses the smaller ASP.NET runtime image to run the published app.

The build also copies `MyLittleChecker.Shared` from the auth service build
context because the business service uses the shared auth constants.

The container listens on port `8080`. Docker Compose maps that to `8083` on the host.
