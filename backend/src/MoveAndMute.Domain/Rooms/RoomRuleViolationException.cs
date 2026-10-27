namespace MoveAndMute.Domain.Rooms;

public sealed class RoomRuleViolationException(string message) : Exception(message);
