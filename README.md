# BookingPlatform

**A hotel booking backend built with .NET 10, designed around microservices architecture and cloud-native principles.**

BookingPlatform is a personal backend engineering project focused on designing and building a distributed hotel booking system. The platform is being developed incrementally, with an emphasis on clear service boundaries, data ownership, maintainability, and cloud deployment.

The goal is not only to implement booking functionality, but also to explore the engineering challenges behind building, deploying, and operating distributed backend systems.

**Repository:** [github.com/Muhammet2332/BookingPlatform](https://github.com/Muhammet2332/BookingPlatform)

---

## Architecture

The target architecture consists of three business services behind a single API Gateway.

External clients communicate exclusively through the API Gateway. Internal services are not directly exposed to external traffic and are responsible for their own business domains and data.

```mermaid
flowchart TB
    Client["Client Applications<br/>Web / Mobile"]
    Gateway["API Gateway<br/>Single Public Entry Point"]

    subgraph Internal["Private Network"]
        Catalog["Catalog Service"]
        Booking["Booking Service"]
        Availability["Availability Service"]

        CatalogDB[("Catalog DB")]
        BookingDB[("Booking DB")]
        AvailabilityDB[("Availability DB")]

        Catalog --> CatalogDB
        Booking --> BookingDB
        Availability --> AvailabilityDB

        Booking -.-> Availability
        Booking -.-> Catalog
    end

    Client --> Gateway
    Gateway --> Catalog
    Gateway --> Booking
    Gateway --> Availability

    classDef implemented fill:#dcfce7,stroke:#15803d,color:#14532d,stroke-width:2px;
    classDef planned fill:#f1f5f9,stroke:#64748b,color:#334155,stroke-dasharray:5 5;
    classDef gateway fill:#ccfbf1,stroke:#0f766e,color:#134e4a,stroke-width:2px;

    class Catalog,CatalogDB implemented;
    class Booking,Availability,BookingDB,AvailabilityDB planned;
    class Gateway gateway;
```

*The diagram represents the target architecture. The Catalog service is currently implemented; the remaining services and gateway integration are part of the development roadmap.*

### Core Services

| Service | Responsibility | Status |
|---|---|---|
| **API Gateway** | Public entry point and request routing | Planned |
| **Catalog** | Room types, rooms, amenities, and catalog data | In progress |
| **Booking** | Reservation creation and booking lifecycle | Planned |
| **Availability** | Room availability and inventory management | Planned |

Each service is intended to own its business logic and persistence, avoiding direct access to another service's database.

---

## Implemented

### Catalog Service

The first service establishes the architectural and technical foundation of the platform.

- Layered architecture separating API, Application, Domain, and Infrastructure concerns.
- RESTful endpoints built with ASP.NET Core Minimal APIs.
- Room and room type management.
- PostgreSQL integration using Entity Framework Core.
- Entity configurations and database migrations.
- Dependency injection and separation of business logic from infrastructure.
- Centralized exception handling with standardized Problem Details responses.
- Liveness and readiness health checks.

### Infrastructure

- Dockerized Catalog API and PostgreSQL database.
- Docker Compose for local multi-container development.
- PostgreSQL health checks and container startup dependencies.
- Persistent database storage using Docker volumes.
- Environment-based configuration for database connection strings.

---

## Technology Stack

| Category | Technologies |
|---|---|
| Language | C# |
| Framework | .NET 10, ASP.NET Core |
| API | Minimal APIs, REST |
| Architecture | Clean Architecture principles, Microservices |
| ORM | Entity Framework Core |
| Database | PostgreSQL 17 |
| Containers | Docker, Docker Compose |
| API Documentation | OpenAPI, Scalar |
| Cloud | Microsoft Azure (planned) |
| CI/CD | GitHub Actions (planned) |

---

## Project Structure

```text
BookingPlatform/
├── src/
│   └── Catalog/
│       ├── Catalog.Api/
│       ├── Catalog.Application/
│       ├── Catalog.Domain/
│       └── Catalog.Infrastructure/
│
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

### Configure environment variables

Create a `.env` file in the repository root:

```env
POSTGRES_DB=catalog_db
POSTGRES_USER=postgres
POSTGRES_PASSWORD=your_local_password
```

Use your own local credentials. Do not commit the `.env` file.

### Run with Docker Compose

```bash
docker compose up --build -d
```

Check running containers:

```bash
docker compose ps
```

View application logs:

```bash
docker compose logs -f catalog-api
```

Stop the environment:

```bash
docker compose down
```

The PostgreSQL data is persisted in the `catalog_data` Docker volume.

### API Documentation

Once the Catalog API is running, its OpenAPI documentation and Scalar UI are available through the configured development environment.

---

## Roadmap

The project is being developed incrementally.

- [x] Establish solution structure and Catalog service layers.
- [x] Implement initial room and room type management APIs.
- [x] Integrate PostgreSQL and Entity Framework Core.
- [x] Containerize Catalog API and database.
- [ ] Implement Booking service and reservation lifecycle.
- [ ] Implement Availability service and availability management.
- [ ] Design and integrate API Gateway.
- [ ] Implement internal service-to-service communication.
- [ ] Introduce authentication and authorization.
- [ ] Add automated testing across services.
- [ ] Set up CI/CD pipelines with GitHub Actions.
- [ ] Deploy the platform to Microsoft Azure.
- [ ] Improve observability, resilience, and cloud infrastructure.

---

## Project Goals

Through BookingPlatform, I aim to gain practical experience in:

- Designing microservices and defining service boundaries.
- Building maintainable backend applications with modern .NET.
- Managing data ownership and consistency across services.
- Implementing secure communication between distributed components.
- Containerizing and deploying applications.
- Automating build, testing, and deployment workflows.
- Working with Microsoft Azure and cloud-native infrastructure.

**This project is actively evolving.** Architecture and implementation decisions will be refined as new services and infrastructure components are introduced.