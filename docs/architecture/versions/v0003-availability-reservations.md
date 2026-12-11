# Architecture Snapshot: v0003 — Availability Reservations

## Metadata

- Version: v0003
- Date: 2026-12-11
- Status: Implemented
- Repository revision: Uncommitted working tree; based on the v0002 implementation
- Supersedes: v0002
- Superseded by: None
- Scope: Availability reservation API, data model, idempotency, date-conflict prevention, migration, and automated tests. Docker/Compose integration is not part of this version.

## Problem and Goals

Booking called an Availability HTTP contract, but the repository had no Availability service to own room/date reservations. This version implements the first Availability service slice and its persistent model.

## Implemented Architecture

- `Availability.Api` exposes `POST /api/availability/reservations`, health checks, development-only OpenAPI, and Scalar.
- `Availability.Application` validates requests, creates a request fingerprint, and maps persistence outcomes to API-level results.
- `Availability.Domain` represents a room reservation and one occupied row per room-night.
- `Availability.Infrastructure` owns `AvailabilityDbContext`, PostgreSQL configuration, EF Core mapping, and the repository.
- Availability owns its reservation data and does not query Catalog or Booking databases.
- `room_reservations` stores reservation identity, operation ID, room ID, date interval, request fingerprint, and creation time.
- `reservation_nights` stores one row for each occupied night. Its composite primary key `(RoomId, Night)` is the database-enforced invariant that prevents two reservations from occupying the same room on the same night, including concurrent requests.
- The interval uses check-in inclusive and check-out exclusive semantics: `[CheckInDate, CheckOutDate)`.
- The service code and migration exist, but this version does not add Availability to Docker Compose or deploy it.

Reservation flow:

1. Validate the required operation UUID, room ID, date interval, and maximum stay duration.
2. Compute a SHA-256 fingerprint from room ID and dates.
3. Return the existing reservation for a repeated operation ID with the same fingerprint, or report conflict if the key is reused with different input.
4. Check for an already-persisted room-night overlap for a useful early conflict response.
5. Save the reservation and all occupied nights in one EF Core `SaveChanges` operation. The PostgreSQL composite primary key resolves races between concurrent requests.
6. Translate a unique violation of `PK_reservation_nights` to HTTP 409; translate a duplicate operation ID to idempotent replay or key-reuse conflict.

## Contracts and State

- Endpoint: `POST /api/availability/reservations`.
- Required header: `Idempotency-Key`, a non-empty UUID in `D` format. Booking sends its persisted Booking ID as this operation ID.
- Request body: `RoomId`, `CheckInDate`, and `CheckOutDate`.
- Successful new reservation: HTTP 201 with `{ "reservationId": "..." }`.
- Successful replay with the same key and request: HTTP 200 with the original reservation ID.
- Invalid request: HTTP 400. Date overlap or operation-key reuse with a different request: HTTP 409. Unexpected errors: HTTP 500 with generic detail.
- Check-in must not be in the past; check-out must be after check-in. The maximum stay duration is 365 nights to bound per-request reservation-slot writes.
- No cancellation, release, update, or availability-query endpoint is implemented in this slice.

## Failure Handling

- A reservation header and all room-night rows are persisted by one `SaveChanges` call; EF Core relational providers execute the multi-row save transactionally.
- If another request reserves any matching `(RoomId, Night)` first, PostgreSQL rejects the second insert through the primary-key constraint; the repository maps that exact constraint violation to a date conflict.
- If concurrent requests share the same operation ID, the unique operation-ID index identifies the persisted reservation and the request fingerprint determines replay versus key conflict.
- Unrelated database errors are rethrown and become generic HTTP 500 responses; they are not treated as availability conflicts.
- This implementation has no cancellation/release compensation and no background cleanup worker.

## Security and Data Handling

- Request values and the operation key are validated server-side; the client cannot choose a reservation ID.
- Logs include structured room and reservation IDs, but not the idempotency key or request dates.
- Authentication, authorization, caller identity, and rate limiting are not implemented. The endpoint must remain internal until access control is added.
- The service does not expose a database port or container configuration in this version. Runtime network boundaries remain to be configured by the operator.
- Problem responses hide internal exception details for unexpected errors.

## Observability

- Successful creation and idempotent replay are logged with structured room/reservation identifiers.
- Expected invalid requests and conflicts are logged at Warning by the global exception handler; unexpected errors are logged at Error.
- Liveness endpoint checks the service process; readiness checks the Availability database.
- No custom latency, throughput, saturation, or error metrics and no distributed tracing are implemented.

## Measurements

No latency, throughput, load, reliability, or resource measurements were collected for this version. All performance values are Not measured; the 365-night validation limit is a configured application constraint, not a measured capacity claim.

## Verification

- The full solution build succeeded after the final implementation changes.
- Visual Studio Test Explorer, project `Booking.Tests` — 20 tests passed, 0 failed.
- Availability API tests use EF Core InMemory and verify creation, idempotency, invalid ranges, overlap conflicts, adjacent-date behavior, room isolation, and the maximum stay limit.
- An in-process contract test sends the real `RoomAvailabilityHttpClient` through the Availability API and verifies successful reservation, idempotent replay, and conflict mapping.
- InMemory tests do not exercise PostgreSQL transaction isolation or the database primary-key race. The unique constraint is present in the generated migration but has not been applied to a real Availability database in this work.
- The migration was generated; no Availability database was provisioned or migrated.
- Docker image, Compose startup, and benchmark validation are not part of this version.

## Decisions and Trade-offs

- A unique room-night row per occupied date was chosen over a PostgreSQL range exclusion constraint. It avoids requiring the `btree_gist` extension and makes each colliding night a standard primary-key conflict.
- This representation uses storage and insert work proportional to the number of nights. The 365-night cap bounds this per reservation.
- A pre-insert overlap query gives a direct conflict response for ordinary requests; database uniqueness remains the correctness boundary for races.
- The Availability contract is exercised end-to-end in-process through Booking's existing typed HTTP client. Availability is not yet runnable in the current Compose topology.
- The test suite uses the repository's existing test project and EF Core InMemory. PostgreSQL-specific race behavior still needs a hands-on local integration verification after the user adds Availability to Compose.

## Migration and Compatibility

- The initial Availability migration creates `room_reservations`, `reservation_nights`, a unique operation-ID index, a reservation foreign key, and the composite `(RoomId, Night)` primary key.
- This is a new service database; the migration does not alter Catalog or Booking schemas.
- The migration has been generated but not applied. The user's next infrastructure task is to add an Availability database and database role to local Compose, then apply this migration without deleting the existing PostgreSQL volume.
- API contract is compatible with Booking's existing HTTP client: method/path, UUID idempotency header, request fields, successful response field, and 409 date-conflict behavior align.
- Rollback drops the new Availability tables only; do not apply rollback to a database with reservation data without reviewing the data-loss impact.

## Limitations and Revisit Criteria

- Availability is not in Docker Compose yet; Booking still uses its deterministic test adapter in tests and requires operator deployment/configuration to use the service.
- PostgreSQL-level concurrent conflict handling has not been verified against a real Availability database.
- There is no cancellation or release operation, so confirmed reservations remain held indefinitely in this slice.
- Authentication/authorization and rate limiting are absent.
- The one-row-per-night representation is bounded to 365 nights per request; revisit it if business requirements need longer stays or high-volume throughput measurements show unacceptable storage/write cost.
- Revisit transaction and persistence behavior after adding a real PostgreSQL integration test and measurable concurrent workload.
