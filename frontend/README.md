# MLC Frontend

This is the web frontend for the app.

It lets users log in, view raw material data, manage specifications, manage batches, and consume or adjust stock. It
talks to the auth service for login and to the business service for raw material work.

## What It Does

The app has two main areas:

- A login page.
- A protected workspace for raw material checking.

The workspace has pages for:

- Active raw material specifications.
- Archived raw material specifications.
- Raw material batches.

Users with the `User` role can read data and consume liberated stock.

Users with the `Admin` role can also create, update, delete, and adjust records.

## How It Is Built

The app is an Angular 21 application.

It uses:

- Angular Router for pages.
- Reactive forms for login, filters, and edit forms.
- Angular signals for local page state.
- Angular `HttpClient` for API calls.
- SCSS for styling.
- Vitest through Angular test tooling.
- Nginx to serve the production build in Docker.

Main folders:

- `src/app/core/auth`: auth API client, session storage, auth guard, and auth models.
- `src/app/core/business`: business API client and business models.
- `src/app/features/login`: login page.
- `src/app/features/session`: protected workspace shell.
- `src/app/features/session/pages/specifications`: active specifications page.
- `src/app/features/session/pages/archived-specifications`: archived specifications page.
- `src/app/features/session/pages/raw-material-batches`: raw material batches page.

## Pages And Routes

### Login

Route:

```text
/login
```

The login page sends the email and password to the auth API.

If login succeeds, the app stores the access token and refresh token in browser local storage and sends the user to
`/session`.

### Session Workspace

Route:

```text
/session
```

This route is protected by an auth guard. If there is no valid local session, the user is sent back to `/login`.

The session workspace shows the current user, role information, workspace counts, refresh, and sign out controls.

### Specifications

Route:

```text
/session/specifications
```

This page shows active raw material specifications.

It can filter specifications by id, name, supplier, and active state.

Admins can create, update, and delete specifications.

### Archived Specifications

Route:

```text
/session/archived-specifications
```

This page shows old specification versions.

It can filter archived specifications by id, name, and supplier.

### Raw Material Batches

Route:

```text
/session/raw-material-batches
```

This page shows raw material batches.

It can filter batches by found name, found supplier, RMSS id, and liberation status.

Admins can create, update, delete, and adjust batch stock.

Users and admins can consume stock from liberated batches.

## API Paths

The frontend uses relative API paths:

- `/api` for the auth service.
- `/business-api` for the business service.

During local Angular development, `proxy.conf.json` sends those paths to:

- `/api` -> `http://localhost:18080`
- `/business-api` -> `http://localhost:8083/api`

The Angular dev server uses this proxy automatically when running `npm start`.

## Session Storage

After login, the app stores tokens in browser local storage:

- `mlc.access_token`
- `mlc.refresh_token`

The app decodes the access token locally to show the email and roles.

The backend APIs still validate the token signature and expiry before accepting protected requests.

## Development Users

The auth API seeds these accounts when it runs in `Development`:

| Email                    | Password    | Role    |
|--------------------------|-------------|---------|
| `test.user@example.com`  | `User123!`  | `User`  |
| `test.admin@example.com` | `Admin123!` | `Admin` |

## Run Locally

From this folder, install dependencies:

```bash
npm ci
```

Start the Angular dev server:

```bash
npm start
```

The app runs at:

```text
http://localhost:4200
```

For the app to work, the backend services should also be running:

- Auth API on `http://localhost:18080`
- Business API on `http://localhost:8083`

From the repository root, this can be started with:

```bash
docker compose up --build auth-api business-api
```

## Build

From this folder:

```bash
npm run build
```

The production build is written to:

```text
dist/mlc-front/browser
```

## Run Tests

From this folder:

```bash
npm test
```

## Docker Image

The `Dockerfile` builds the app in two stages:

1. It uses the Node image to install dependencies and run the Angular production build.
2. It uses the Nginx image to serve the built static files.

The container listens on port `80`.

In Docker Compose, the frontend is exposed at:

```text
http://localhost:8082
```

The included `nginx.conf` serves the Angular app and exposes Nginx status on port `8085`. It does not contain the local
Angular dev proxy. In a deployed setup, a reverse proxy must route `/api` and `/business-api` to the backend services.

The swarm compose file uses Traefik for those routes.
