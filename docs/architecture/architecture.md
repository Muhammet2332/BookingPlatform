# BookingPlatform Architecture History

This index compares implemented architecture snapshots. Measurements are included only when collected under a documented workload and environment.

| Version | Status | Date | Key change | Booking workflow | Persistence / consistency | Measured performance | Verification | Previous version |
|---|---|---|---|---|---|---|---|---|
| [v0001 — Repository baseline](versions/v0001-baseline.md) | Superseded | 2026-12-09 | Booking service scaffolded; no booking API workflow | Create/cancel methods were unimplemented | Booking PostgreSQL model with no idempotency data | Not measured | Baseline inspection only | None |
| [v0002 — Idempotent booking creation](versions/v0002-booking-creation.md) | Superseded | 2026-12-09 | Booking creation through Catalog and an Availability contract | Synchronous create; retries resume by UUID idempotency key | Booking persists Pending before the downstream reservation call | Not measured | Build succeeded; 10 tests passed | v0001 |
| [v0003 — Availability reservations](versions/v0003-availability-reservations.md) | Implemented | 2026-12-11 | Availability service code, migration, and reservation endpoint added | Booking's Availability contract now has a service implementation | Separate Availability database; room-night composite key prevents duplicate occupancy | Not measured | Build/test verification in snapshot | v0002 |

## Reading the history

- Each version file records the architecture as it existed at that version, not a future proposal.
- `Not measured` means no benchmark result is available; it must not be interpreted as zero or as a performance target.
- Performance comparisons require the same workload and comparable environment. No performance comparison is currently available.
