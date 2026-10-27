namespace MoveAndMute.Infrastructure.Persistence;

public sealed class PuzzleImageAsset
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public Guid GuestSessionId { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public DateTimeOffset UploadedAtUtc { get; set; }
    public MoveAndMute.Domain.Rooms.PuzzleRoom Room { get; set; } = null!;
}
