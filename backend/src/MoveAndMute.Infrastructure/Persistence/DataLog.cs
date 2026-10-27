namespace MoveAndMute.Infrastructure.Persistence;

public sealed class DataLog
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string Level { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int EventId { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Exception { get; set; }
}
