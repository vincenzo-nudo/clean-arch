# CleanArch.SharedKernel/README.md

## Purpose
Small set of **cross-cutting primitives** not tied to any single bounded context.

## Put here
- `Errors/ApiException.cs`, `Errors/CommonErrors.cs`
- Very generic helpers only

## Do not put here
- Identity-specific enums or error catalogs
- EF or ASP.NET types

## References
- Outbound: referenced by all other projects
- Inbound: none

## Example layout
