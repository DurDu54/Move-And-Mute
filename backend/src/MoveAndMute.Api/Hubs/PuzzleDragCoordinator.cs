namespace MoveAndMute.Api.Hubs;

public sealed class PuzzleDragCoordinator(TimeProvider timeProvider)
{
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan MinimumUpdateInterval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan MinimumDropInterval = TimeSpan.FromMilliseconds(100);
    private readonly object _gate = new();
    private readonly Dictionary<(string RoomCode, int PieceIndex), Lease> _leases = [];
    private readonly Dictionary<Guid, DateTimeOffset> _lastDropByGuest = [];

    public Guid? TryBegin(string roomCode, int pieceIndex, Guid guestSessionId, string connectionId)
    {
        lock (_gate)
        {
            var key = (roomCode, pieceIndex);
            var now = timeProvider.GetUtcNow();
            if (_leases.Values.Any(lease => lease.ConnectionId == connectionId && now - lease.LastActivityAtUtc <= LeaseDuration))
                return null;
            if (_leases.TryGetValue(key, out var current) && now - current.LastActivityAtUtc <= LeaseDuration)
                return null;

            var operationId = Guid.NewGuid();
            _leases[key] = new Lease(operationId, guestSessionId, connectionId, now, now);
            return operationId;
        }
    }

    public DragUpdate? TryUpdate(string roomCode, int pieceIndex, Guid operationId, Guid guestSessionId, string connectionId)
    {
        lock (_gate)
        {
            var now = timeProvider.GetUtcNow();
            if (!TryGetLease(roomCode, pieceIndex, operationId, guestSessionId, connectionId, now, out var lease) || lease.IsCompleting)
                return null;
            if (now - lease.LastUpdateAtUtc < MinimumUpdateInterval) return null;
            lease.LastActivityAtUtc = now;
            lease.LastUpdateAtUtc = now;
            lease.Sequence++;
            return new DragUpdate(pieceIndex, lease.Sequence);
        }
    }

    public bool TryBeginCompletion(string roomCode, int pieceIndex, Guid operationId, Guid guestSessionId, string connectionId)
    {
        lock (_gate)
        {
            var now = timeProvider.GetUtcNow();
            if (!TryGetLease(roomCode, pieceIndex, operationId, guestSessionId, connectionId, now, out var lease) || lease.IsCompleting)
                return false;
            if (_lastDropByGuest.TryGetValue(guestSessionId, out var previousDrop) && now - previousDrop < MinimumDropInterval)
                return false;
            if (_lastDropByGuest.Count > 10_000)
            {
                foreach (var expiredGuest in _lastDropByGuest.Where(entry => now - entry.Value > TimeSpan.FromMinutes(10))
                             .Select(entry => entry.Key).ToArray())
                    _lastDropByGuest.Remove(expiredGuest);
            }
            lease.IsCompleting = true;
            lease.LastActivityAtUtc = now;
            _lastDropByGuest[guestSessionId] = now;
            return true;
        }
    }

    public bool Release(string roomCode, int pieceIndex, Guid operationId, string connectionId)
    {
        lock (_gate)
        {
            var key = (roomCode, pieceIndex);
            return _leases.TryGetValue(key, out var lease) && lease.OperationId == operationId &&
                lease.ConnectionId == connectionId && _leases.Remove(key);
        }
    }

    public IReadOnlyList<int> ReleaseConnection(string roomCode, string connectionId)
    {
        lock (_gate)
        {
            var pieceIndices = _leases
                .Where(pair => pair.Key.RoomCode == roomCode && pair.Value.ConnectionId == connectionId)
                .Select(pair => pair.Key.PieceIndex)
                .ToArray();
            foreach (var pieceIndex in pieceIndices) _leases.Remove((roomCode, pieceIndex));
            return pieceIndices;
        }
    }

    private bool TryGetLease(string roomCode, int pieceIndex, Guid operationId, Guid guestSessionId,
        string connectionId, DateTimeOffset now, out Lease lease)
    {
        if (_leases.TryGetValue((roomCode, pieceIndex), out lease!) &&
            now - lease.LastActivityAtUtc <= LeaseDuration && lease.OperationId == operationId &&
            lease.GuestSessionId == guestSessionId && lease.ConnectionId == connectionId)
            return true;
        _leases.Remove((roomCode, pieceIndex));
        return false;
    }

    private sealed class Lease(Guid operationId, Guid guestSessionId, string connectionId,
        DateTimeOffset lastActivityAtUtc, DateTimeOffset lastUpdateAtUtc)
    {
        public Guid OperationId { get; } = operationId;
        public Guid GuestSessionId { get; } = guestSessionId;
        public string ConnectionId { get; } = connectionId;
        public DateTimeOffset LastActivityAtUtc { get; set; } = lastActivityAtUtc;
        public DateTimeOffset LastUpdateAtUtc { get; set; } = lastUpdateAtUtc;
        public long Sequence { get; set; }
        public bool IsCompleting { get; set; }
    }
}

public sealed record DragUpdate(int PieceIndex, long Sequence);
