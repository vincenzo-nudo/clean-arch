# CleanArch.Api.Contracts/README.md

## Purpose
**HTTP** request/response DTOs used by API, tests, and UI clients.

## Put here
- `Identity/Signup.cs` → contains `SignupRequest` and `SignupResponse` in one file
- `Common/ApiErrorDto.cs` (optional)

## Do not put here
- Integration events between bounded contexts
- EF entities or domain objects

## References
- Outbound: referenced by `Api`, `Tests`, UI
- Inbound: none (keep it independent)

## Example layout
