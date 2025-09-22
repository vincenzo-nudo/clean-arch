# CleanArch.Api/README.md

## Purpose
HTTP host that maps requests to **Application** use cases. No business logic here.

## Put here
- `Controllers/` (thin endpoints)
- `Filters/` (e.g., `HttpResponseExceptionFilter`)
- `Program.cs` (DI, middleware, Swagger, localization)

## Do not put here
- EF Core, Identity, SMTP, background workers
- Use case orchestration or rules

## References
- Outbound: `CleanArch.Application`, `CleanArch.Api.Contracts`, `CleanArch.Infrastructure`, `CleanArch.SharedKernel`, `CleanArch.Contracts`
- Inbound: entrypoint only (nothing references the API)

## Example layout
