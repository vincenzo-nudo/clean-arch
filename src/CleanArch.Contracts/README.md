# CleanArch.Contracts/README.md

## Purpose
**Integration contracts** between bounded contexts and future services.

## Put here
- `Integration/Identity/Identity.Events.cs`  
  e.g., `UserRegistered`, `EmailConfirmationRequested`

## Do not put here
- HTTP DTOs, validation attributes, EF concerns

## References
- Outbound: referenced by `Application`, `Infrastructure`, other services
- Inbound: none

## Example layout
