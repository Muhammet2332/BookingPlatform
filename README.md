# BookingPlatform

**A hotel booking backend built with .NET 10, designed around microservices architecture and cloud-native principles.**

BookingPlatform is a personal backend engineering project focused on designing and building a distributed hotel booking system. The platform is being developed incrementally, with an emphasis on clear service boundaries, data ownership, maintainability, and cloud deployment.

The goal is not only to implement booking functionality, but also to explore the engineering challenges behind building, deploying, and operating distributed backend systems.

**Repository:** [github.com/Muhammet2332/BookingPlatform](https://github.com/Muhammet2332/BookingPlatform)

---

## Architecture

The repository currently contains three business services with separate service boundaries and data ownership. Catalog and Booking are included in the local Docker Compose setup. Availability is implemented in source code but is not yet containerized or connected to the Compose runtime. The API Gateway is planned, not implemented.

```mermaid
flowchart TB
    Client["Client Applications"]
    Gateway["API Gateway<br/>Planned"]

    subgraph Compose["Current local Compose setup"]
        Catalog["Catalog API"]
        Booking["Booking API"]
        PostgreSQL[("PostgreSQL container")]
        CatalogDB[("Catalog database")]
        BookingDB[("Booking database")]

        Catalog --> CatalogDB
        Booking --> BookingDB
        CatalogDB --> PostgreSQL
        BookingDB --> PostgreSQL
        Booking -->|HTTP| Catalog
    end

    Availability["Availability API<br/>Implemented; not in Compose"]
    AvailabilityDB[("Availability database<br/>Not provisioned in Compose")]
    Availability --> AvailabilityDB

    Client -.-> Gateway
    Gateway -.-> Catalog
    Gateway -.-> Booking
    Gateway -.-> Availability
    Booking -.->|HTTP contract implemented; runtime URL not configured in Compose| Availability

    classDef implemented fill:#dcfce7,stroke:#15803d,color:#14532d,stroke-width:2px;
    classDef planned fill:#f1f5f9,stroke:#64748b,color:#334155,stroke-dasharray:5 5;
    classDef gateway fill:#ccfbf1,stroke:#0f766e,color:#134e4a,stroke-width:2px;

    class Catalog,Booking,PostgreSQL,CatalogDB,BookingDB,Availability implemented;
    class AvailabilityDB planned;
    class Gateway gateway;
```

*The diagram distinguishes implemented service code from the current local runtime. The Booking-to-Availability HTTP contract is implemented and tested in-process, but the Compose configuration does not yet configure or run that integration. The PostgreSQL container is shared locally; each service uses its own database.*

### Core Services

| Service | Responsibility | Current status |
|---|---|---|
| **API Gateway** | Public entry point and request routing | Planned; not implemented |
| **Catalog** | Room types, rooms, amenities, and catalog data | API and PostgreSQL persistence implemented; included in Compose |
| **Booking** | Booking creation and booking state | Creation flow and PostgreSQL persistence implemented; included in Compose; lifecycle is incomplete |
| **Availability** | Room/date reservations and conflict prevention | Reservation API, persistence model, and initial migration implemented; not included in Compose |

Each service owns its business logic and persistence. Services communicate through HTTP contracts rather than accessing another service's database.

---

## Implemented

### Catalog Service

- Layered API, Application, Domain, and Infrastructure projects.
- ASP.NET Core Minimal API endpoints for room and room-type data.
- PostgreSQL persistence with Entity Framework Core and migrations.
- Centralized Problem Details exception handling and liveness/readiness health checks.

### Booking Service

- Layered service structure with PostgreSQL persistence.
- `POST /api/bookings` reads room status and nightly price from Catalog, then requests a reservation through the Availability HTTP contract.
- UUID idempotency keys, persisted Pending state, and retry recovery for uncertain downstream outcomes.
- Cancellation and the complete booking lifecycle are not implemented.

### Availability Service

- Layered service structure with PostgreSQL persistence configuration and an initial EF Core migration.
- `POST /api/availability/reservations` creates an idempotent room/date reservation.
- A composite `(RoomId, Night)` database key prevents two reservations from occupying the same room on the same night.
- Booking's typed HTTP client has an in-process contract test against the Availability API.
- The migration has not been applied to a real Availability database; PostgreSQL concurrency behavior has not been verified.

### Infrastructure

- Dockerized Catalog and Booking APIs with a shared local PostgreSQL container and separate service databases.
- Docker Compose for local multi-container development.
- PostgreSQL and API health checks with container startup dependencies.
- Persistent database storage using Docker volumes.
- Environment-based configuration for database connection strings and service URLs.
- Availability containerization and Compose integration remain a hands-on development step.

---

## Technology Stack

| Category | Technologies |
|---|---|
| Language | C# |
| Framework | .NET 10, ASP.NET Core |
| API | Minimal APIs, REST, typed HTTP clients |
| Architecture | Layered services, Clean Architecture principles, microservices |
| ORM | Entity Framework Core |
| Database | PostgreSQL 17 |
| Containers | Docker, Docker Compose (local Catalog and Booking setup) |
| API Documentation | OpenAPI, Scalar |
| Cloud | Microsoft Azure (planned) |
| CI/CD | GitHub Actions (planned) |

---

## Project Structure

```text
BookingPlatform/
├── src/
│   ├── Availability/
│   │   ├── Availability.Api/
│   │   ├── Availability.Application/
│   │   ├── Availability.Domain/
│   │   └── Availability.Infrastructure/
│   ├── Booking/
│   │   ├── Booking.Api/
│   │   ├── Booking.Application/
│   │   ├── Booking.Domain/
│   │   └── Booking.Infrastructure/
│   └── Catalog/
│       ├── Catalog.Api/
│       ├── Catalog.Application/
│       ├── Catalog.Domain/
│       └── Catalog.Infrastructure/
├── tests/
├── docker-compose.yml
└── BookingPlatform.slnx
```

Each service is intended to have its own application layers and infrastructure configuration.

---

## Getting Started

### Prerequisites

- .NET 10 SDK
- Docker Desktop or Docker Engine
- Git

### Clone the repository

```bash
git clone https://github.com/Muhammet2332/BookingPlatform.git
cd BookingPlatform
```

### Configure local Compose

The current Compose file expects `POSTGRES_DB`, `POSTGRES_USER`, and `POSTGRES_PASSWORD` to be set in the environment or in an untracked root `.env` file. Use local-only credentials and never commit `.env` files. The Catalog and Booking connection strings use their own database credentials; make sure the PostgreSQL instance is initialized with the databases and roles required by the Compose configuration before starting the APIs. Do not delete the existing PostgreSQL volume to troubleshoot startup.

### Run the current Compose services

```bash
docker compose up --build -d
```

Check service status and health:

```bash
docker compose ps
```

View logs:

```bash
docker compose logs -f catalog-api booking-api
```

Stop the containers while preserving database data:

```bash
docker compose down
```

PostgreSQL data is stored in the `catalog_data` Docker volume. The APIs are bound to loopback on ports 8080 (Catalog) and 8081 (Booking). Availability is not part of this Compose setup yet.

### API Documentation

Catalog and Booking expose OpenAPI/Scalar in their configured development environment. The current Compose configuration sets `ASPNETCORE_ENVIRONMENT=Production`, so development-only API documentation is not available through that setup by default.

### Build and tests

Build the solution and run the existing test project:

```bash
dotnet build BookingPlatform.slnx
dotnet test tests/Booking.Tests/Booking.Tests.csproj
```

The latest verified test run for this implementation completed with 20 passed and 0 failed. Tests use in-memory persistence for API behavior; they do not verify PostgreSQL concurrency or replace running the services against the local Compose database.

---

## Roadmap

The project is being developed incrementally. Completed items describe implemented code; they do not imply production readiness.

- [x] Establish the solution structure and Catalog service layers.
- [x] Implement initial room and room-type APIs with PostgreSQL persistence.
- [x] Add Catalog and Booking to the local Docker Compose setup.
- [x] Implement Booking creation with Catalog lookup and an idempotent Availability contract.
- [x] Implement the initial Availability reservation API, persistence model, and migration.
- [ ] Add Availability to Docker Compose and verify its PostgreSQL migration and concurrency behavior.
- [ ] Complete booking cancellation and reservation release.
- [ ] Design and integrate the API Gateway.
- [ ] Add authentication, authorization, and appropriate rate limiting.
- [ ] Add PostgreSQL-backed integration and concurrency tests.
- [ ] Set up CI/CD pipelines with GitHub Actions.
- [ ] Build telemetry and collect repeatable performance measurements.
- [ ] Evaluate and deploy to Microsoft Azure.

---

## Security and Current Limitations

This is a learning project and is not production-ready. Authentication, authorization, and rate limiting are not implemented. Do not expose the APIs to untrusted networks. Local Compose publishes the Catalog and Booking ports on loopback; keep credentials in local environment configuration and out of source control. Availability is not yet deployed or wired into the Compose runtime.

No latency, throughput, load, or resource measurements have been collected. Performance figures will be documented only after running a repeatable workload in a recorded environment. The Availability migration has been generated but not applied to a real database, and its PostgreSQL concurrency behavior remains unverified.

## Project Goals

Through BookingPlatform, I aim to gain practical experience in:

- Designing microservices and defining service boundaries.
- Building maintainable backend applications with modern .NET.
- Managing data ownership and consistency across services.
- Implementing secure communication between distributed components.
- Containerizing and deploying applications.
- Automating build, testing, and deployment workflows.
- Working with Microsoft Azure and cloud-native infrastructure.
- Collecting telemetry and using measurements to guide architectural decisions.

Architecture history and implemented-version snapshots are maintained in [`docs/architecture/architecture.md`](docs/architecture/architecture.md).

**This project is actively evolving.** Architecture and implementation decisions will be refined as new services and infrastructure components are introduced.
