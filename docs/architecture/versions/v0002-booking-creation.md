# Architecture Snapshot: v0002 — Idempotent Booking Creation

## Metadata

- Version: v0002
- Date: 2026-12-09
- Status: Implemented
- Repository revision: Uncommitted working tree based on `da2f9fa`
- Supersedes: v0001
- Superseded by: None
- Scope: Synchronous Booking creation, Catalog room lookup, Availability reservation contract, persistence, API errors, and automated tests

## Problem and Goals

The Booking service had no working create endpoint. This version adds a minimal creation flow that obtains room data from Catalog, reserves dates through an Availability contract, and supports safe retries when the result of a downstream request is uncertain.

## Implemented Architecture

- `Booking.Api` exposes `POST /api/bookings`.
- `Booking.Application` coordinates request validation, Catalog lookup, idempotency, pricing, Availability reservation, and state updates.
- `Booking.Domain` owns booking invariants and the Pending, Confirmed, and Rejected creation states. Existing Cancelled and Completed states remain.
- `Booking.Infrastructure` owns PostgreSQL persistence and typed HTTP clients.
- Catalog is called over HTTP using `GET /api/rooms/{id}`. The room's `BasePricePerNight` and `Status` are read from the Catalog response. Booking does not access the Catalog database.
- Availability is represented by an HTTP client contract at `POST /api/availability/reservations`. A production Availability service is not present in this repository. Booking API tests replace that client with a deterministic adapter.
- Booking API tests also replace the Catalog application client; separate HTTP-client contract tests validate the current Catalog response shape and the Availability request/response contract.
- Booking persistence owns the booking, its idempotency key, the request fingerprint, and the returned Availability reservation ID.

Creation flow:

1. Validate the UUID `Idempotency-Key`, room ID, stay dates, and guest count.
2. For a new key, read the room from Catalog and calculate total price from the Catalog nightly price and number of nights.
3. Persist a Pending booking before calling Availability.
4. Call Availability with the Booking ID as a stable downstream idempotency key.
5. Mark the booking Confirmed after a reservation response, or Rejected when Availability reports a date conflict.
6. Return the same booking for a repeated key with the same request; reject reuse of the key with a different request.

## Contracts and State

- Request body: `RoomId`, `CheckInDate`, `CheckOutDate`, and `GuestsCount`. Client-supplied price is not accepted.
- Required header: `Idempotency-Key`, a non-empty UUID in `D` format.
- Successful creation returns HTTP 201 and a `BookingResponse` body.
- Error mapping: invalid request 400; missing room 404; room/date or idempotency conflict 409; unavailable dependency 503; invalid upstream response 502; unexpected error 500.
- Catalog lookup uses `GET api/rooms/{roomId}` relative to configured `Services:Catalog:BaseUrl`.
- Availability reserve uses `POST api/availability/reservations`, with room ID and stay dates in the body and Booking ID in the `Idempotency-Key` header. HTTP 409 means the requested dates cannot be reserved. A successful response contains a non-empty reservation UUID.
- HTTP clients use a configured timeout of five seconds. Automatic retries are not configured.
- Total price is the Catalog nightly price multiplied by the number of nights. Taxes, fees, currency conversion, and guest capacity are not modeled in this version.

## Failure Handling

- Pending state is committed before the Availability call.
- If Availability commits a reservation but its response is lost, the Booking remains Pending. A client retry with the same header resumes the existing Booking and calls Availability with the same Booking ID, so the Availability contract must make repeated calls idempotent.
- If Booking cannot save the final confirmation, the persisted Pending record can be resumed by another request using the same key.
- An Availability conflict is persisted as Rejected; a repeat with the same key returns the same conflict without reserving again.
- No background reconciliation worker or compensation endpoint is implemented. A Pending booking can remain until the client retries. This is an explicit limitation of the synchronous first version.
- If the deployed Availability service does not honor the downstream idempotency key, duplicate reservations remain possible and the integration must not be considered safe for production.

## Security and Data Handling

- Booking validates untrusted request fields and calculates price from Catalog rather than trusting a client price.
- Logs use structured Booking/room identifiers and do not include the idempotency key, guest data, dates, or price.
- Authentication, authorization, caller identity, booking ownership, and rate limiting are not implemented. The endpoint must not be exposed to untrusted production traffic until access control and abuse protection are added.
- The idempotency UUID is globally unique in the Booking database. Because identity scoping is not available yet, clients must treat the key as sensitive and not reuse or disclose it.
- Catalog and Availability base URLs are configuration, not credentials. Production deployments must configure trusted HTTPS endpoints and appropriate network boundaries.
- Error responses do not expose stack traces or internal details for unexpected failures.

## Observability

- Booking service logs a structured information event on confirmation and idempotent replay.
- Typed clients log structured warnings on network errors, timeouts, unsuccessful upstream responses, and malformed JSON without logging request payloads.
- The global exception handler logs expected 4xx responses at Warning and 5xx responses at Error.
- Existing liveness/readiness endpoints remain.
- No custom latency, throughput, error-rate, or resource metrics are implemented.

## Measurements

No performance measurements were collected for this version. Latency, throughput, load capacity, and resource usage are Not measured. No target or estimated figures are presented as observed results.

## Verification

- Visual Studio `run_build` for solution `BookingPlatform.slnx` — succeeded.
- Visual Studio Test Explorer, project filter `Booking.Tests` — 10 tests passed, 0 failed.
- Tests exercise the HTTP API with EF Core InMemory and deterministic Catalog/Availability adapters, plus isolated service HTTP-client contract tests; PostgreSQL behavior is not covered.
- The EF Core migration was generated and its SQL script was inspected; it was not applied to a database.
- Benchmark: not run.

## Decisions and Trade-offs

- Catalog remains the authoritative source for room status and nightly price.
- Availability is called synchronously and remains the owner of room-date reservation state.
- Pending persistence plus downstream idempotency is used instead of a distributed transaction, Saga, Outbox, or message broker.
- The client retry is the only recovery mechanism in this version; it keeps the architecture small but does not recover abandoned Pending bookings automatically.
- The test adapter is deterministic and local to the test project. It does not claim that a real Availability service exists.
- EF Core InMemory is used for API-level automated tests; it does not prove PostgreSQL concurrency or unique-index behavior.

## Migration and Compatibility

- The Booking table gains an idempotency UUID, request fingerprint, and nullable Availability reservation UUID; a unique index protects idempotency keys.
- Existing rows are backfilled with their existing Booking ID as the unique idempotency key and the literal `legacy` fingerprint before the new columns are made required. Existing booking business data is preserved.
- The create endpoint is new. No existing Booking endpoint contract is changed.
- Rollback removes only the added schema fields and index; it does not delete booking rows.

## Limitations and Revisit Criteria

- There is no Availability service implementation in this repository; successful production creation requires an endpoint that implements the documented contract.
- Catalog does not expose room capacity, so guest count cannot be checked against capacity.
- Authentication, authorization, booking ownership, and rate limiting are absent.
- No background reconciliation exists for abandoned Pending operations.
- No real-PostgreSQL integration or performance benchmark has been performed.
- Revisit the recovery mechanism if Pending operations accumulate, client retries are unreliable, or Availability cannot guarantee idempotency.
- Revisit service timeout and throughput policy only after collecting repeatable measurements under a documented workload.
