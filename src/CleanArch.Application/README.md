# CleanArch.Application/README.md

## Purpose
Use cases as **vertical slices**. Orchestrates behavior via **ports** (abstractions). No infrastructure.

## Put here
- `Identity/RegisterUser.cs` → `Command` + `Handler` in the same file
- `Abstractions/` → `IIdentityStore`, `IOutboxWriter`
- `AppKernel.cs` → in-process bus and pipeline behaviors (if kept here)

## Do not put here
- EF Core, Identity types, SMTP/HTTP clients
- Controllers or Program.cs

## References
- Outbound: `CleanArch.Domain` (entities/VOs), `CleanArch.Contracts` (integration events), `CleanArch.SharedKernel` (exceptions)
- Inbound: called by `CleanArch.Api`; implemented by `CleanArch.Infrastructure`

## Example layout
