# Architecture Documentation Instructions

Use this document when creating or updating architecture history for BookingPlatform.

## Source of truth

- Describe only architecture and behavior present in the repository at the snapshot revision.
- Inspect implementation, configuration, migrations, tests, and deployment files before documenting them.
- Distinguish implemented behavior from planned work and external contracts that are not yet deployed.
- Write repository documentation in English.
- Do not rewrite or remove previous snapshots. Add a new version when architecture changes materially.

## Documentation layout

- `docs/architecture/architecture.md` is the index and comparison table.
- `docs/architecture/versions/vNNNN-short-name.md` is an immutable snapshot for one architecture version.
- Keep the same section order and headings in every version snapshot so readers can compare versions consistently.
- Update the index when a snapshot is added or its status changes.

## Required snapshot template

Every version file must contain these sections in this order:

1. `# Architecture Snapshot: vNNNN — Name`
2. `## Metadata` — version, date, status, repository revision, supersedes, superseded by, and scope.
3. `## Problem and Goals` — the problem addressed and the intended behavior.
4. `## Implemented Architecture` — components, responsibilities, data ownership, deployment/runtime boundaries, and a concise flow or diagram where useful.
5. `## Contracts and State` — HTTP or messaging contracts, request/response semantics, domain states, error behavior, idempotency, timeout, and retry rules.
6. `## Failure Handling` — failure scenarios, persisted state, retry/recovery behavior, compensation, and unresolved failure modes.
7. `## Security and Data Handling` — authentication/authorization, trust boundaries, validation, secrets, sensitive logs/data, network exposure, and known limitations.
8. `## Observability` — structured logs, metrics, traces, health checks, and operational signals actually implemented.
9. `## Measurements` — measured values, benchmark method and environment, or an explicit statement that no measurements were collected.
10. `## Verification` — exact build/test/analysis commands and observed results; never claim an unexecuted check passed.
11. `## Decisions and Trade-offs` — decisions, alternatives considered, benefits, costs, and rejected complexity.
12. `## Migration and Compatibility` — database/API changes, backward compatibility, data migration, rollback considerations, and destructive effects.
13. `## Limitations and Revisit Criteria` — known gaps and concrete conditions that should trigger reevaluation.

## Measurement rules

- Never invent throughput, latency, load, reliability, cost, or capacity figures.
- Label each numeric statement as `Measured`, `Configured`, `Target`, or `Estimated` when its meaning could be ambiguous.
- Only `Measured` values describe observed performance. Provide the test tool/version, workload, duration, host/container limits, data volume, build/revision, repetitions, and raw result location where available.
- Mark absent values as `Not measured`; do not fill gaps with plausible estimates.
- Compare performance values only when the workload and measurement environment are comparable. Explain any differences.
- Keep benchmark scripts, configuration, and safe synthetic data in the repository when they are part of the measurement process.

## Comparison index

The index must contain a row per snapshot with at least: version, status, date, key architectural change, Booking workflow, persistence/consistency approach, measured performance (or `Not measured`), verification status, and links to the previous/current snapshots.

Use the same comparison fields for all versions. Do not compare unlike measurements as if they were equivalent. Clearly mark a snapshot `Proposed`, `Implemented`, or `Superseded`.

## Change workflow

1. Read the current index and latest snapshot.
2. Inspect repository evidence and identify the new version boundary.
3. Create a new snapshot without editing historical facts.
4. Update the index and cross-links.
5. Record only verification and measurements actually produced during the change.
6. Review documentation against source code and configuration before completion.
