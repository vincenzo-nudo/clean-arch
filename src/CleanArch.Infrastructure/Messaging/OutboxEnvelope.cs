namespace CleanArch.Infrastructure.Messaging;

public sealed record OutboxEnvelope(
    Guid Id,
    string Type,
    short Version,
    string Payload,
    DateTime OccurredOnUtc);
