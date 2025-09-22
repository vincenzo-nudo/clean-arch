using CleanArch.Infrastructure.Identity.Persistence;

namespace CleanArch.Infrastructure.Identity.Outbox;
public sealed class EfOutboxWriter : IOutboxWriter
{
    private readonly IdentityContext _db;

    public EfOutboxWriter(IdentityContext db)
    {
        _db = db;
    }

    public async Task WriteAsync(object message, CancellationToken ct)
    {
        var type = message.GetType();
        var json = JsonSerializer.Serialize(message, type);
        var now = DateTime.UtcNow;

        var row = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = type.FullName!,
            Version = 1,
            Payload = json,
            OccurredOnUtc = now,
            AvailableAtUtc = now,
            Status = OutboxStatus.Pending
        };

        _db.OutboxMessages.Add(row);
        await _db.SaveChangesAsync(ct); 
    }
}
