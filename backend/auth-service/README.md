# Auth Service

This service is the backend API for login and user identity.

It creates users, checks passwords, gives the frontend access tokens, and manages refresh tokens. Other services, like the business service, trust the JWT access tokens made by this service.

## What It Does

The service has five main jobs:

- Register new users.
- Log users in with email and password.
- Create JWT access tokens.
- Create and rotate refresh tokens.
- Log users out by revoking refresh tokens.

It also stores audit logs for auth actions, such as successful login, failed login, refresh, and logout.

## How Login Works

The frontend sends an email and password to the login endpoint.

If the password is valid, the service returns:

- `userId`
- `email`
- `accessToken`
- `expiresAtUtc`
- `refreshToken`
- `refreshTokenExpiresAtUtc`

The access token is a short-lived JWT. It is sent to protected APIs with:

```text
Authorization: Bearer <accessToken>
```

The refresh token lasts longer. It can be exchanged for a new access token and a new refresh token.

Refresh tokens are not stored as plain text in the database. The service stores a SHA-256 hash of the token.

## How It Is Built

The service is a .NET 10 ASP.NET Core Web API.

The code is split into projects:

- `MyLittleChecker.Auth.API`: the API project. It contains startup code, controllers, JWT auth, OpenAPI, rate limiting, metrics, and health checks.
- `MyLittleChecker.BLL`: the business layer. It contains DTOs, auth services, JWT creation, and refresh-token security.
- `MyLittleChecker.DAL`: the data layer. It contains EF Core entities, database context, and migrations.
- `MyLittleChecker.Shared`: shared constants used by the auth service and business service.
- `MyLittleChecker.Tests`: tests for auth security behavior.

The service uses:

- ASP.NET Core Identity for users, passwords, lockout, and roles.
- PostgreSQL for storage.
- Entity Framework Core for database access and migrations.
- JWT bearer tokens for protected endpoints.
- Refresh tokens stored as hashes.
- Rate limiting on controller endpoints.
- OpenTelemetry and Prometheus metrics.
- Scalar/OpenAPI in development.

## Main API Areas

### Auth

Base route: `/api/Auth`

Important endpoints:

- `POST /api/Auth/register`
- `POST /api/Auth/login`
- `POST /api/Auth/refresh`
- `POST /api/Auth/logout`

Register creates a user account with the `User` role. It does not start a full login session by itself.

Login returns an access token and refresh token.

Refresh revokes the old refresh token and creates a new access token plus a new refresh token.

Logout revokes the supplied refresh token. Existing access tokens remain valid until they expire.

### Users

Base route: `/api/Users`

`GET /api/Users/me` returns the user id, email, and roles from the validated JWT.

This is used to check that a bearer token is valid.

### Health

`GET /health` returns a simple status response:

```json
{ "status": "ok" }
```

## Authentication And Roles

The service creates JWT access tokens with:

- user id in the `sub` claim
- email in the `email` claim
- roles in the `role` claim

The shared roles are:

- `User`
- `Admin`

The shared policy is:

- `BusinessUser`: allows users with the `User` or `Admin` role.

The JWT settings must match in every service that accepts these tokens:

- `Jwt__Issuer`
- `Jwt__Audience`
- `Jwt__Key`

The signing key must be at least 32 bytes long.

## Development Users

When the API runs in `Development`, it seeds two test users:

- `test.user@example.com` with password `User123!` and role `User`
- `test.admin@example.com` with password `Admin123!` and role `Admin`

These users are for local development only.

## Database

The service uses PostgreSQL.

The local default connection string is in `MyLittleChecker.Auth.API/appsettings.json`:

```json
"DefaultConnection": "Host=localhost;Port=55433;Database=authdb;Username=postgres;Password=postgres"
```

When the app starts, it applies pending EF Core migrations automatically.

It also seeds the `User` and `Admin` roles if they do not already exist.

In Docker Compose, the database service is named `postgres`, and the API connects to it on port `5432` inside the Docker network.

For the Swarm deployment, the service can also build its database connection
from these environment variables:

- `DB_HOST`
- `DB_PORT`
- `DB_NAME`
- `DB_USER`
- `DB_PASSWORD_FILE`

The JWT signing key can be loaded from `JWT_KEY_FILE`. These file-based values
are used with Docker secrets in `docker-compose.swarm.yml`.

## Rate Limiting

All controller endpoints use a fixed-window rate limit.

The login endpoint allows fewer requests than other auth endpoints:

- Login: 5 requests per minute per IP and path.
- Other controller endpoints: 20 requests per minute per IP and path.

If the limit is reached, the API returns HTTP `429`.

## Run With Docker Compose

From the repository root:

```bash
docker compose up --build auth-api
```

The API is exposed at:

```text
http://localhost:18080
```

The compose setup also starts the auth PostgreSQL database.

## Build Locally

From this folder:

```bash
dotnet restore MyLittleChecker.Auth.API/MyLittleChecker.Auth.API.csproj
dotnet build MyLittleChecker.Auth.API/MyLittleChecker.Auth.API.csproj
```

To run the API locally:

```bash
dotnet run --project MyLittleChecker.Auth.API/MyLittleChecker.Auth.API.csproj
```

Make sure PostgreSQL is running and reachable with the connection string in `appsettings.json`.

## Run Tests

From this folder:

```bash
dotnet test MyLittleChecker.Tests/MyLittleChecker.Tests.csproj
```

## Docker Image

The `Dockerfile` builds the API in two stages:

1. It uses the .NET SDK image to restore and publish the app.
2. It uses the smaller ASP.NET runtime image to run the published app.

The container listens on port `8080`. Docker Compose maps that to `18080` on the host.
