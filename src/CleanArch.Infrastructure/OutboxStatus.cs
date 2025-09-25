namespace CleanArch.Infrastructure;

// Outbox status for infra/identity outbox messages.
public enum OutboxStatus
{
    Pending = 0,
    Processing = 1,
    Processed = 2,
    Failed = 3
}