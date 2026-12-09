# Architecture Snapshot: v0001 — Repository Baseline

## Metadata

- Version: v0001
- Date: 2026-12-09
- Status: Superseded
- Repository revision: `da2f9fa` plus the inspected working tree
- Supersedes: None
- Superseded by: v0002
- Scope: Existing Booking and Catalog service architecture before Booking creation was implemented

## Problem and Goals

BookingPlatform was establishing a layered .NET service structure. The Booking service had persistence and application scaffolding, but did not yet support booking creation or cancellation.

## Implemented Architecture

- Catalog was the implemented service, with API, Application, Domain, and Infrastructure projects.
- Booking had API, Application, Domain, and Infrastructure projects and an EF Core PostgreSQL persistence context.
- The Booking database stored room ID, stay dates, guest count, total price, status, and creation time.
- Booking owned its persistence model. No direct Catalog database access was present.
- Booking's API exposed liveness/readiness checks and a service root, but no booking endpoints.
- Catalog exposed HTTP endpoints for room and room-type management.
- Availability and the API Gateway were not implemented.

## Contracts and State

- Booking service interface declared get/list/create/cancel operations.
- `CreateAsync` and `CancelAsync` threw `NotImplementedException`.
- Booking states were Pending, Confirmed, Cancelled, and Completed.
- There was no idempotency key, Catalog integration, or Availability contract.

## Failure Handling

- Booking's global exception handler returned a generic HTTP 500 response for all exceptions.
- No external service calls or partial-failure recovery existed in Booking.
- No retry, compensation, or reconciliation behavior existed.

## Security and Data Handling

- Authentication and authorization were not implemented.
- Booking had no API endpoints that returned booking records.
- No availability reservation could be initiated.
- Secrets and production credentials are not documented here.

## Observability

- Booking had an exception handler with error logging.
- Booking exposed health-check routes.
- No booking workflow logs, metrics, or distributed tracing were implemented.

## Measurements

No latency, throughput, load, reliability, or resource measurements were collected for this baseline.

## Verification

- Repository and project files were inspected before implementation.
- No test project was present in the solution at this snapshot.
- No benchmark was run for this snapshot.

## Decisions and Trade-offs

- The solution used separate service projects and PostgreSQL persistence for Booking.
- The Booking implementation remained a scaffold until service contracts and lifecycle behavior were defined.
- No distributed workflow pattern was present.

## Migration and Compatibility

- The initial Booking table had no idempotency or Availability reservation fields.
- No booking creation API contract was exposed.
- This snapshot records the previous source state; it is retained for comparison and is not a migration plan.

## Limitations and Revisit Criteria

- Booking could not create or cancel reservations.
- No test project or performance baseline existed.
- Authentication/authorization and ownership were not implemented.
