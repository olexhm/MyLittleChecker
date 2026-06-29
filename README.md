# My Little Checker

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Angular](https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1?logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
![Ansible](https://img.shields.io/badge/Ansible-Infrastructure%20as%20Code-EE0000?logo=ansible&logoColor=white)
![Prometheus](https://img.shields.io/badge/Prometheus-Monitoring-E6522C?logo=prometheus&logoColor=white)
![Grafana](https://img.shields.io/badge/Grafana-Dashboards-F46800?logo=grafana&logoColor=white)

My Little Checker is a full-stack raw-material checking application, written as a final project in DevOps training.
The repository contains an application layer, consisting of two ASP.NET backends and an Angular frontend, as well as
an infrastructure layer, consisting of Dockerfiles and Docker Compose files for local development and Docker Swarm
orchestration,
monitoring with Prometheus and Grafana, and on-premises infrastructure definition with Bash and Python helper scripts
and IaC
configuration management with Ansible.

It is a functional MVP of an ERP system and Infrastructure around it.
The project was designed, developed, and deployed over a two-week period by a team of
[Krzysztof](https://gitlab.com/heretic_cris) and [Oleksandr](https://github.com/olexhm)

Additional documentation is available in the README files located deeper throughout the repository.

## Application Preview

![Login screen](assets/screen-login.png)

The login screen is the entry point for seeded development users and regular
application accounts. Authenticated users receive JWT-based sessions that are
used by the frontend when calling the auth and business APIs.

![Main raw-material checker interface](assets/screen-inteface.png)

The main interface focuses on raw-material specifications and batches. Users
can review available records and consume stock, while admins can manage
specifications, create batches, adjust quantities, and archive obsolete data.

## Infrastructure Overview

![Infrastructure addressing scheme](assets/ip_infra_scheme.png)

The infrastructure diagram shows the planned development environment: service
hosts, database nodes, monitoring components, routing, and the private IP
addressing scheme used by the Docker Swarm and supporting infrastructure.

## Credits

The presentation included in this repository uses several icons from **Flaticon**.

### Icon authors

- **Freepik** (Data Center, Exam, Lab, Worker, Support, Production)
  - https://www.flaticon.com/authors/freepik

- **orvipixel** (Redundant)
  - https://www.flaticon.com/authors/orvipixel

- **Maniprasanth** (QR Code)
  - https://www.flaticon.com/authors/maniprasanth

Flaticon: https://www.flaticon.com/

## Repository Layout

| Path                         | Purpose                                                                                                                                                                        |
|------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `frontend/mlc-front`         | Angular 21 frontend for the application. See `frontend/README.md`.                                                                                                             |
| `backend/auth-service`       | ASP.NET Core auth API using Identity, JWT access tokens, refresh-token rotation, roles and audit records. See `backend/auth-service/README.md`.                                |
| `backend/business-service`   | ASP.NET Core business API for raw-material specifications, archived specifications, batch checks, stock adjustment, and consumption. See `backend/business-service/README.md`. |
| `prometheus`                 | Prometheus scrape configuration used by the monitoring compose files.                                                                                                          |
| `grafana`                    | Grafana datasource provisioning.                                                                                                                                               |
| `infra`                      | Proxmox and Ansible tooling for the development infrastructure. See `infra/README.md`.                                                                                         |
| `docker-compose.yml`         | Local stack for the frontend image, both APIs, both databases, Prometheus, Grafana, and PostgreSQL exporters.                                                                  |
| `docker-compose.swarm.yml`   | Docker Swarm deployment file using prebuilt registry images and Traefik routing.                                                                                               |
| `docker-compose-watcher.yml` | Monitoring stack for the watcher host with Prometheus, Grafana, DB exporters, and an Nginx exporter.                                                                           |

## Local Docker Stack

From the repository root:

```bash
docker compose up --build
```

Published services:

| Service                | URL / Port               | Notes                                                                                                                                                                   |
|------------------------|--------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Angular frontend image | `http://localhost:8082`  | Serves the built Angular app with Nginx. The current Nginx config does not proxy `/api` or `/business-api`; use Angular dev server for the full local browser workflow. |
| Auth API               | `http://localhost:18080` | Container port `8080`; applies EF Core migrations at startup.                                                                                                           |
| Business API           | `http://localhost:8083`  | Container port `8080`; validates JWTs issued by the auth API.                                                                                                           |
| Auth PostgreSQL        | `localhost:55433`        | Database `authdb`, user/password `postgres`.                                                                                                                            |
| Business PostgreSQL    | `localhost:5434`         | Database `mlrmcheckerdb`, user/password `postgres`.                                                                                                                     |
| Prometheus             | `http://localhost:9090`  | Uses `prometheus/prometheus.yml`. Current targets are aimed at the development hostnames/exporters, not a fully local scrape setup.                                     |
| Grafana                | `http://localhost:3000`  | Login `admin` / `grafana`; datasource is provisioned from `grafana/datasource.yml`.                                                                                     |

Stop containers:

```bash
docker compose down
```

Remove local database and monitoring volumes:

```bash
docker compose down -v
```

## Development Users

When the auth API runs with `ASPNETCORE_ENVIRONMENT=Development`, it seeds these
accounts:

| Email                    | Password    | Role    |
|--------------------------|-------------|---------|
| `test.user@example.com`  | `User123!`  | `User`  |
| `test.admin@example.com` | `Admin123!` | `Admin` |

`User` tokens can read business data and consume raw-material batches. `Admin`
tokens can also create, update, delete, and adjust business records.

## Frontend Development

The frontend is an Angular 21 app using npm 11.8.0. See `frontend/mlc-front`.

## Backend Development

Both backend APIs target `.NET 10`, use EF Core with PostgreSQL, validate a JWT
signing key of at least 32 bytes, expose Prometheus metrics, and apply pending
migrations at startup. See `backend/`.

## API Surface

Auth API:

| Method | Path                 | Notes                                          |
|--------|----------------------|------------------------------------------------|
| `GET`  | `/health`            | Liveness check.                                |
| `POST` | `/api/auth/register` | Create an account.                             |
| `POST` | `/api/auth/login`    | Return access and refresh tokens.              |
| `POST` | `/api/auth/refresh`  | Rotate refresh token and return a new session. |
| `POST` | `/api/auth/logout`   | Revoke a refresh token.                        |
| `GET`  | `/api/users/me`      | Return current authenticated user details.     |

Business API:

| Method   | Path                                | Access     |
|----------|-------------------------------------|------------|
| `GET`    | `/api/users/me`                     | User/Admin |
| `GET`    | `/api/RMSS/GetByFilter`             | User/Admin |
| `GET`    | `/api/RMSS/GetOneById/{id}`         | User/Admin |
| `POST`   | `/api/RMSS/Create_RMSS`             | Admin      |
| `PATCH`  | `/api/RMSS/Update_RMSS/{id}`        | Admin      |
| `DELETE` | `/api/RMSS/Delete_RMSS/{id}`        | Admin      |
| `GET`    | `/api/OldRMSS/GetByFilter`          | User/Admin |
| `GET`    | `/api/OldRMSS/GetOneById/{id}`      | User/Admin |
| `GET`    | `/api/RawMatBatch/GetByFilter`      | User/Admin |
| `GET`    | `/api/RawMatBatch/GetById/{id}`     | User/Admin |
| `POST`   | `/api/RawMatBatch/Create_RMB`       | Admin      |
| `PATCH`  | `/api/RawMatBatch/Update_RMB/{id}`  | Admin      |
| `PATCH`  | `/api/RawMatBatch/Adjust_RMB/{id}`  | Admin      |
| `PATCH`  | `/api/RawMatBatch/Consume_RMB/{id}` | User/Admin |
| `DELETE` | `/api/RawMatBatch/Delete_RMB/{id}`  | Admin      |

In development, both APIs map OpenAPI and Scalar API reference endpoints.

## Deployment And Infrastructure

`docker-compose.swarm.yml` targets a Docker Swarm environment. It expects images
from `mlc-dev-registry.ci.mlc.tff:5000`, routes traffic through Traefik, and
uses external PostgreSQL hosts from the development infrastructure.

`infra` contains the Proxmox VM helper and Ansible inventory/playbooks used to
build that environment. Start with `infra/README.md` before running those tools.

## Current Limitations & Improvement Opportunities

- Expand the cluster to at least three nodes, as it was intended, for high availability and quorum support.
- Increase backend and frontend test coverage.
- Introduce a Kafka / RabbitMQ message queueing.
- Add a Redis / Valkey caching layer to reduce database load.
- Consider Kubernetes instead of Docker Swarm for future scalability and resilience.
- Eliminate remaining single points of failure through service and infrastructure redundancy.
- Consider Terraform instead of current custom script for Proxmox VE virtual resources management.
