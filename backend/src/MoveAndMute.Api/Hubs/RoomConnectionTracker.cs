namespace MoveAndMute.Api.Hubs;

public sealed class RoomConnectionTracker
{
    private readonly object _gate = new();
    private readonly Dictionary<(string RoomCode, Guid GuestId), HashSet<string>> _connections = [];

    public void Add(string roomCode, Guid guestId, string connectionId)
    {
        lock (_gate)
        {
            if (!_connections.TryGetValue((roomCode, guestId), out var connections))
                _connections[(roomCode, guestId)] = connections = [];
            connections.Add(connectionId);
        }
    }

    public bool Remove(string roomCode, Guid guestId, string connectionId)
    {
        lock (_gate)
        {
            if (!_connections.TryGetValue((roomCode, guestId), out var connections)) return true;
            connections.Remove(connectionId);
            if (connections.Count > 0) return false;
            _connections.Remove((roomCode, guestId));
            return true;
        }
    }

    public IReadOnlyList<string> GetConnections(string roomCode, Guid guestId)
    {
        lock (_gate)
            return _connections.TryGetValue((roomCode, guestId), out var connections)
                ? connections.ToArray()
                : [];
    }

    public IReadOnlyList<string> RemoveAll(string roomCode, Guid guestId)
    {
        lock (_gate)
        {
            if (!_connections.Remove((roomCode, guestId), out var connections)) return [];
            return connections.ToArray();
        }
    }
}
