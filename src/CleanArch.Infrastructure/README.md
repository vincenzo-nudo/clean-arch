# CleanArch.Infrastructure/README.md

## Purpose
Concrete adapters for Application ports: EF Core, ASP.NET Identity, Outbox, background workers, DI modules.

## Put here
Bootstrap/
IdentityModule.cs // registers DbContext, Identity, Outbox, Worker
Identity/
Persistence/
IdentityContext.cs
Migrations/
Stores/
AspNetIdentityStore.cs // implements IIdentityStore
Outbox/
EfOutboxWriter.cs // implements IOutboxWriter
IdentityOutboxWorker.cs // hosted service processing the outbox
Options/
DbOptions.cs

## Do not put here
- Use case orchestration or business rules
- Controller code or HTTP DTOs

## References
- Outbound: implements ports from `CleanArch.Application`; uses `CleanArch.Contracts` for event payloads; uses `CleanArch.SharedKernel` for exceptions
- Inbound: referenced by `CleanArch.Api` at startup

## Notes
Group by **bounded context** (`Identity/...`) so writers/workers are clearly scoped.
