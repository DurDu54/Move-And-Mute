namespace MoveAndMute.Domain.Rooms;

public sealed class RoomMember
{
    private RoomMember()
    {
        DisplayName = string.Empty;
    }

    private RoomMember(Guid guestSessionId, string displayName, DateTimeOffset joinedAtUtc, bool isOwner)
    {
        Id = Guid.NewGuid();
        GuestSessionId = guestSessionId;
        DisplayName = NormalizeDisplayName(displayName);
        JoinedAtUtc = joinedAtUtc;
        LastSeenAtUtc = joinedAtUtc;
        IsOwner = isOwner;
    }

    public Guid Id { get; private set; }
    public Guid GuestSessionId { get; private set; }
    public string DisplayName { get; private set; }
    public DateTimeOffset JoinedAtUtc { get; private set; }
    public DateTimeOffset LastSeenAtUtc { get; private set; }
    public DateTimeOffset? DisconnectedAtUtc { get; private set; }
    public DateTimeOffset? SeatReservedUntilUtc { get; private set; }
    public DateTimeOffset? RemovedAtUtc { get; private set; }
    public bool IsOwner { get; private set; }
    public VoiceJoinStatus VoiceStatus { get; private set; }
    public bool WasKickedFromRoom { get; private set; }
    public RoomRejoinStatus RejoinStatus { get; private set; }
    public DateTimeOffset? RejoinRequestedAtUtc { get; private set; }
    public bool IsConnected => RemovedAtUtc is null && DisconnectedAtUtc is null;
    public bool IsDisconnected => RemovedAtUtc is null && DisconnectedAtUtc is not null;
    public bool IsRemoved => RemovedAtUtc is not null;

    public static RoomMember Create(Guid guestSessionId, string displayName, DateTimeOffset now, bool isOwner = false)
    {
        if (guestSessionId == Guid.Empty)
        {
            throw new RoomRuleViolationException("Guest session is required.");
        }

        return new RoomMember(guestSessionId, displayName, now, isOwner);
    }

    public void Reconnect(DateTimeOffset now)
    {
        if (IsRemoved || DisconnectedAtUtc is null || SeatReservedUntilUtc is null || SeatReservedUntilUtc < now)
        {
            throw new RoomRuleViolationException("The member's room seat is no longer reserved.");
        }

        DisconnectedAtUtc = null;
        SeatReservedUntilUtc = null;
        LastSeenAtUtc = now;
    }

    public void MarkDisconnected(DateTimeOffset now, TimeSpan reservation)
    {
        if (IsRemoved)
        {
            return;
        }

        DisconnectedAtUtc ??= now;
        SeatReservedUntilUtc ??= now.Add(reservation);
        LastSeenAtUtc = now;
    }

    public void MarkSeen(DateTimeOffset now)
    {
        if (!IsRemoved)
        {
            LastSeenAtUtc = now;
        }
    }

    public void Remove(DateTimeOffset now)
    {
        if (IsOwner)
        {
            throw new RoomRuleViolationException("The room owner cannot be removed before ownership is transferred.");
        }

        RemovedAtUtc ??= now;
        SeatReservedUntilUtc = null;
        VoiceStatus = VoiceJoinStatus.NotRequested;
        WasKickedFromRoom = true;
        RejoinStatus = RoomRejoinStatus.None;
        RejoinRequestedAtUtc = null;
    }

    public void RequestRejoin(DateTimeOffset now)
    {
        if (!WasKickedFromRoom || !IsRemoved)
            throw new RoomRuleViolationException("This guest does not need owner approval to rejoin.");
        if (RejoinStatus == RoomRejoinStatus.Approved)
            return;
        if (RejoinStatus == RoomRejoinStatus.Rejected)
            RejoinRequestedAtUtc = now;
        RejoinStatus = RoomRejoinStatus.PendingApproval;
        RejoinRequestedAtUtc ??= now;
    }

    public void ApproveRejoin()
    {
        if (RejoinStatus != RoomRejoinStatus.PendingApproval)
            throw new RoomRuleViolationException("There is no pending room rejoin request.");
        RejoinStatus = RoomRejoinStatus.Approved;
    }

    public void RejectRejoin()
    {
        if (RejoinStatus != RoomRejoinStatus.PendingApproval)
            throw new RoomRuleViolationException("There is no pending room rejoin request.");
        RejoinStatus = RoomRejoinStatus.Rejected;
    }

    public void RequestVoiceJoin()
    {
        if (!IsConnected) throw new RoomRuleViolationException("A connected room member is required.");
        VoiceStatus = IsOwner ? VoiceJoinStatus.Approved : VoiceJoinStatus.PendingApproval;
    }

    public void ApproveVoiceJoin()
    {
        if (VoiceStatus != VoiceJoinStatus.PendingApproval)
            throw new RoomRuleViolationException("There is no pending voice request.");
        VoiceStatus = VoiceJoinStatus.Approved;
    }

    public void RejectVoiceJoin()
    {
        if (VoiceStatus != VoiceJoinStatus.PendingApproval)
            throw new RoomRuleViolationException("There is no pending voice request.");
        VoiceStatus = VoiceJoinStatus.NotRequested;
    }

    public void RemoveFromVoice()
    {
        VoiceStatus = VoiceJoinStatus.NotRequested;
    }

    internal void ExpireReservation(DateTimeOffset now)
    {
        RemovedAtUtc ??= now;
        SeatReservedUntilUtc = null;
    }

    internal void SetOwner(bool isOwner)
    {
        IsOwner = isOwner;
    }

    private static string NormalizeDisplayName(string displayName)
    {
        var normalized = displayName.Trim();
        if (normalized.Length is < 1 or > 24)
        {
            throw new RoomRuleViolationException("Guest name must be between 1 and 24 characters.");
        }

        return normalized;
    }
}
