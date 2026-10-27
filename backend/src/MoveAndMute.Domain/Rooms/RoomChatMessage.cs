namespace MoveAndMute.Domain.Rooms;

public sealed class RoomChatMessage
{
    private RoomChatMessage()
    {
        DisplayName = string.Empty;
        Content = string.Empty;
    }

    private RoomChatMessage(
        Guid id,
        Guid roomId,
        Guid senderMemberId,
        Guid guestSessionId,
        string displayName,
        string content,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        RoomId = roomId;
        SenderMemberId = senderMemberId;
        GuestSessionId = guestSessionId;
        DisplayName = displayName;
        Content = content;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid RoomId { get; private set; }
    public Guid SenderMemberId { get; private set; }
    public Guid GuestSessionId { get; private set; }
    public string DisplayName { get; private set; }
    public string Content { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static RoomChatMessage Create(
        Guid roomId,
        Guid senderMemberId,
        Guid guestSessionId,
        string displayName,
        string content,
        DateTimeOffset createdAtUtc)
    {
        var normalizedName = displayName.Trim();
        var normalizedContent = content.Trim();
        if (roomId == Guid.Empty || senderMemberId == Guid.Empty || guestSessionId == Guid.Empty)
            throw new RoomRuleViolationException("Chat sender and room are required.");
        if (normalizedName.Length is < 1 or > 24)
            throw new RoomRuleViolationException("Guest name must be between 1 and 24 characters.");
        if (normalizedContent.Length is < 1 or > 500)
            throw new RoomRuleViolationException("Chat messages must contain between 1 and 500 characters.");

        return new RoomChatMessage(Guid.NewGuid(), roomId, senderMemberId, guestSessionId,
            normalizedName, normalizedContent, createdAtUtc);
    }
}
