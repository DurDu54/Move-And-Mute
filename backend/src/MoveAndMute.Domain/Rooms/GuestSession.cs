namespace MoveAndMute.Domain.Rooms;

public sealed class GuestSession
{
    private GuestSession()
    {
        TokenHash = string.Empty;
    }

    public GuestSession(string tokenHash, DateTimeOffset now)
    {
        if (tokenHash.Length != 64 || tokenHash.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new ArgumentException("Guest session token hash must be a SHA-256 hex digest.", nameof(tokenHash));
        }

        Id = Guid.NewGuid();
        TokenHash = tokenHash.ToLowerInvariant();
        CreatedAtUtc = now;
        LastSeenAtUtc = now;
    }

    public Guid Id { get; private set; }
    public string TokenHash { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset LastSeenAtUtc { get; private set; }

    public void MarkSeen(DateTimeOffset now) => LastSeenAtUtc = now;
}
