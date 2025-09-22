# CleanArch.Domain/README.md

## Purpose
Business core for your product contexts. Framework-agnostic.

## Put here
- `Entities/`, `Aggregates/`
- `ValueObjects/` (e.g., `Email`, `Language`)
- Domain events if needed

## Do not put here
- Identity persistence details
- HTTP or infrastructure code

## References
- Outbound: referenced by `CleanArch.Application`
- Inbound: none

## Example layout
