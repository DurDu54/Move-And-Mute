using System.Net;

namespace MoveAndMute.Infrastructure.Persistence;

public sealed class TrafficAccessLog
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
    public IPAddress? ClientIp { get; set; }
    public string? GuestTokenHash { get; set; }
    public string? Nickname { get; set; }
    public string Service { get; set; } = "api";
    public string Host { get; set; } = string.Empty;
    public int DestinationPort { get; set; }
    public string Method { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public long? ResponseBytes { get; set; }
    public long DurationMilliseconds { get; set; }
    public string RequestId { get; set; } = string.Empty;
}
