namespace MoveAndMute.Domain.Rooms;

public sealed class PuzzleRoom
{
    private static readonly int[] AllowedCapacities = [2, 3, 4, 5, 6, 8];
    private static readonly int[] AllowedPieceCounts = [48, 96, 192, 384];
    private readonly List<RoomMember> _members = [];

    private PuzzleRoom()
    {
        Code = string.Empty;
        Name = string.Empty;
        ImagePreset = string.Empty;
    }

    private PuzzleRoom(
        string code,
        string name,
        int capacity,
        RoomVisibility visibility,
        PuzzleGeometry geometry,
        int pieceCount,
        bool showPlacementGuides,
        string imagePreset,
        RoomMember owner,
        DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        Code = NormalizeCode(code);
        Name = NormalizeRoomName(name);
        Capacity = ValidateCapacity(capacity);
        if (!Enum.IsDefined(visibility)) throw new RoomRuleViolationException("Room visibility is invalid.");
        if (!Enum.IsDefined(geometry)) throw new RoomRuleViolationException("Puzzle geometry is invalid.");
        Visibility = visibility;
        Geometry = geometry;
        PieceCount = ValidatePieceCount(pieceCount);
        ShowPlacementGuides = showPlacementGuides;
        ImagePreset = NormalizeImagePreset(imagePreset);
        NextPuzzleGeometry = geometry;
        NextPuzzlePieceCount = pieceCount;
        NextPuzzleShowPlacementGuides = showPlacementGuides;
        NextPuzzleImagePreset = ImagePreset;
        CreatedAtUtc = now;
        LastActivityAtUtc = now;
        _members.Add(owner);
    }

    public Guid Id { get; private set; }
    public string Code { get; private set; }
    public string Name { get; private set; }
    public int Capacity { get; private set; }
    public RoomVisibility Visibility { get; private set; }
    public PuzzleGeometry Geometry { get; private set; }
    public int PieceCount { get; private set; }
    public bool ShowPlacementGuides { get; private set; }
    public bool IsPieceTrayOpen { get; private set; } = true;
    public string ImagePreset { get; private set; }
    public PuzzleGeometry NextPuzzleGeometry { get; private set; }
    public int NextPuzzlePieceCount { get; private set; }
    public bool NextPuzzleShowPlacementGuides { get; private set; }
    public string NextPuzzleImagePreset { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset LastActivityAtUtc { get; private set; }
    public DateTimeOffset? OwnerHandoffDueAtUtc { get; private set; }
    public DateTimeOffset? EndedAtUtc { get; private set; }
    public IReadOnlyCollection<RoomMember> Members => _members;
    public int CurrentMemberCount => _members.Count(member => !member.IsRemoved);
    public int ConnectedMemberCount => _members.Count(member => member.IsConnected);

    public static PuzzleRoom Create(
        string code,
        string name,
        int capacity,
        RoomVisibility visibility,
        PuzzleGeometry geometry,
        int pieceCount,
        bool showPlacementGuides,
        string imagePreset,
        Guid ownerGuestSessionId,
        string ownerDisplayName,
        DateTimeOffset now)
    {
        var owner = RoomMember.Create(ownerGuestSessionId, ownerDisplayName, now, isOwner: true);
        return new PuzzleRoom(code, name, capacity, visibility, geometry, pieceCount, showPlacementGuides, imagePreset, owner, now);
    }

    public RoomMember Join(Guid guestSessionId, string displayName, DateTimeOffset now)
    {
        EnsureRoomOpen();

        var priorKick = FindLatestRoomKick(guestSessionId);
        if (priorKick is { RejoinStatus: not RoomRejoinStatus.Approved })
            throw new RoomRuleViolationException("The room owner must approve this guest's rejoin request.");

        var existing = _members
            .Where(member => member.GuestSessionId == guestSessionId && !member.IsRemoved)
            .OrderByDescending(member => member.JoinedAtUtc)
            .ThenBy(member => member.Id)
            .FirstOrDefault();

        if (existing is not null)
        {
            if (existing.IsConnected)
            {
                existing.MarkSeen(now);
                return existing;
            }

            if (existing.SeatReservedUntilUtc >= now)
            {
                existing.Reconnect(now);
                OnMemberConnected(existing, now);
                Touch(now);
                return existing;
            }

            existing.Remove(now);
        }

        if (CurrentMemberCount >= Capacity)
        {
            throw new RoomRuleViolationException("This room is full.");
        }

        var member = RoomMember.Create(guestSessionId, displayName, now);
        _members.Add(member);
        OnMemberConnected(member, now);
        Touch(now);
        return member;
    }

    public RoomMember Resume(Guid guestSessionId, DateTimeOffset now)
    {
        EnsureRoomOpen();
        var member = FindMember(guestSessionId)
            ?? throw new RoomRuleViolationException("This guest is not a member of the room.");
        if (member.IsDisconnected)
        {
            member.Reconnect(now);
            OnMemberConnected(member, now);
        }
        else
        {
            member.MarkSeen(now);
        }
        return member;
    }

    public void Disconnect(Guid guestSessionId, DateTimeOffset now)
    {
        var member = FindActiveMember(guestSessionId);
        var activeCount = CurrentMemberCount;
        var reservation = activeCount == 1 ? TimeSpan.FromHours(1) : TimeSpan.FromMinutes(30);
        member.MarkDisconnected(now, reservation);

        if (member.IsOwner)
        {
            OwnerHandoffDueAtUtc ??= now.AddMinutes(5);
        }

        Touch(now);
    }

    public int RecoverConnectionsAfterRestart(DateTimeOffset now)
    {
        var connectedMembers = _members.Where(member => member.IsConnected).ToArray();
        foreach (var member in connectedMembers)
        {
            var reservation = CurrentMemberCount == 1 ? TimeSpan.FromHours(1) : TimeSpan.FromMinutes(30);
            member.MarkDisconnected(now, reservation);
            if (member.IsOwner) OwnerHandoffDueAtUtc ??= now.AddMinutes(5);
        }
        if (connectedMembers.Length > 0) Touch(now);
        return connectedMembers.Length;
    }

    public bool RemoveDisconnectedMember(Guid ownerGuestSessionId, Guid memberId, DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        var member = _members.SingleOrDefault(candidate => candidate.Id == memberId && !candidate.IsRemoved);
        if (member is null || !member.IsDisconnected)
        {
            return false;
        }

        member.Remove(now);
        Touch(now);
        EndIfEmpty(now);
        return true;
    }

    public void KickMember(Guid ownerGuestSessionId, Guid memberId, DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        var member = _members.SingleOrDefault(candidate => candidate.Id == memberId && !candidate.IsRemoved);
        if (member is null) throw new RoomRuleViolationException("The player is no longer in this room.");
        member.Remove(now);
        Touch(now);
        EndIfEmpty(now);
    }

    public void RequestVoiceJoin(Guid guestSessionId, DateTimeOffset now)
    {
        FindActiveMember(guestSessionId).RequestVoiceJoin();
        Touch(now);
    }

    public void LeaveVoice(Guid guestSessionId, DateTimeOffset now)
    {
        FindActiveMember(guestSessionId).RemoveFromVoice();
        Touch(now);
    }

    public void ApproveVoiceJoin(Guid ownerGuestSessionId, Guid memberId, DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        FindActiveMemberById(memberId).ApproveVoiceJoin();
        Touch(now);
    }

    public void RejectVoiceJoin(Guid ownerGuestSessionId, Guid memberId, DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        FindActiveMemberById(memberId).RejectVoiceJoin();
        Touch(now);
    }

    public void RemoveFromVoice(Guid ownerGuestSessionId, Guid memberId, DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        FindActiveMemberById(memberId).RemoveFromVoice();
        Touch(now);
    }

    public bool RequestRoomRejoin(Guid guestSessionId, DateTimeOffset now)
    {
        var kicked = FindLatestRoomKick(guestSessionId);
        if (kicked is null) return false;
        kicked.RequestRejoin(now);
        Touch(now);
        return true;
    }

    public RoomRejoinStatus? GetRoomRejoinStatus(Guid guestSessionId) => FindLatestRoomKick(guestSessionId)?.RejoinStatus;

    public bool NeedsOwnerApprovalToRejoin(Guid guestSessionId) =>
        FindLatestRoomKick(guestSessionId) is { RejoinStatus: not RoomRejoinStatus.Approved };

    public void ApproveRoomRejoin(Guid ownerGuestSessionId, Guid memberId, DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        FindPendingRoomRejoin(memberId).ApproveRejoin();
        Touch(now);
    }

    public void RejectRoomRejoin(Guid ownerGuestSessionId, Guid memberId, DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        FindPendingRoomRejoin(memberId).RejectRejoin();
        Touch(now);
    }

    public bool IsApprovedVoicePair(Guid senderGuestSessionId, Guid targetMemberId)
    {
        var sender = FindMember(senderGuestSessionId);
        var target = _members.SingleOrDefault(member => member.Id == targetMemberId && !member.IsRemoved);
        return sender is { IsConnected: true, VoiceStatus: VoiceJoinStatus.Approved } &&
            target is { IsConnected: true, VoiceStatus: VoiceJoinStatus.Approved };
    }

    public Guid GetGuestSessionId(Guid memberId) => FindActiveMemberById(memberId).GuestSessionId;

    public Guid GetMemberGuestSessionId(Guid memberId) => _members.SingleOrDefault(member => member.Id == memberId && !member.IsRemoved)?.GuestSessionId
        ?? throw new RoomRuleViolationException("The player is no longer in this room.");

    public void SetPieceTrayOpen(Guid ownerGuestSessionId, bool isOpen, DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        if (IsPieceTrayOpen == isOpen) return;
        IsPieceTrayOpen = isOpen;
        Touch(now);
    }

    public void UpdateNextPuzzleSettings(
        Guid ownerGuestSessionId,
        PuzzleGeometry geometry,
        int pieceCount,
        bool showPlacementGuides,
        string imagePreset,
        DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        if (!Enum.IsDefined(geometry)) throw new RoomRuleViolationException("Puzzle geometry is invalid.");
        NextPuzzleGeometry = geometry;
        NextPuzzlePieceCount = ValidatePieceCount(pieceCount);
        NextPuzzleShowPlacementGuides = showPlacementGuides;
        NextPuzzleImagePreset = NormalizeImagePreset(imagePreset);
        Touch(now);
    }

    public void StartNextPuzzle(Guid ownerGuestSessionId, DateTimeOffset now)
    {
        EnsureOwner(ownerGuestSessionId);
        Geometry = NextPuzzleGeometry;
        PieceCount = NextPuzzlePieceCount;
        ShowPlacementGuides = NextPuzzleShowPlacementGuides;
        ImagePreset = NextPuzzleImagePreset;
        Touch(now);
    }

    public RoomLifecycleChanges ProcessLifecycle(DateTimeOffset now)
    {
        var removedMembers = new List<Guid>();
        Guid? newOwnerId = null;
        if (OwnerHandoffDueAtUtc is { } handoffDue && handoffDue <= now && _members.Any(member => member.IsOwner && !member.IsConnected))
        {
            var successor = _members
                .Where(member => member.IsConnected && !member.IsOwner)
                .OrderBy(member => member.JoinedAtUtc)
                .ThenBy(member => member.Id)
                .FirstOrDefault();

            if (successor is not null)
            {
                _members.Single(member => member.IsOwner).SetOwner(false);
                successor.SetOwner(true);
                newOwnerId = successor.Id;
                OwnerHandoffDueAtUtc = null;
            }
        }

        foreach (var member in _members.Where(member => member.IsDisconnected && member.SeatReservedUntilUtc is { } until && until <= now))
        {
            // An isolated room can expire before ownership has been handed off. Reservation expiry is
            // an internal lifecycle action and must be able to release the owner's final seat too.
            member.ExpireReservation(now);
            removedMembers.Add(member.Id);
        }

        EndIfEmpty(now);
        if (removedMembers.Count > 0 || newOwnerId is not null || EndedAtUtc is not null)
        {
            Touch(now);
        }

        return new RoomLifecycleChanges(removedMembers, newOwnerId, EndedAtUtc);
    }

    public RoomMember? FindMember(Guid guestSessionId) => _members
        .Where(member => member.GuestSessionId == guestSessionId && !member.IsRemoved)
        .OrderByDescending(member => member.JoinedAtUtc)
        .ThenBy(member => member.Id)
        .FirstOrDefault();

    private RoomMember? FindLatestRoomKick(Guid guestSessionId) => _members
        .Where(member => member.GuestSessionId == guestSessionId && member.WasKickedFromRoom)
        .OrderByDescending(member => member.RemovedAtUtc)
        .ThenByDescending(member => member.JoinedAtUtc)
        .FirstOrDefault();

    private RoomMember FindPendingRoomRejoin(Guid memberId) => _members.SingleOrDefault(member =>
        member.Id == memberId && member.WasKickedFromRoom && member.RejoinStatus == RoomRejoinStatus.PendingApproval)
        ?? throw new RoomRuleViolationException("There is no pending room rejoin request.");

    private RoomMember FindActiveMemberById(Guid memberId) => _members.SingleOrDefault(member =>
        member.Id == memberId && member.IsConnected)
        ?? throw new RoomRuleViolationException("The player is no longer connected to this room.");

    public bool IsExpired(DateTimeOffset now) => EndedAtUtc is not null ||
        (_members.All(member => member.IsRemoved || (member.IsDisconnected && member.SeatReservedUntilUtc < now)) && ConnectedMemberCount == 0);

    private void OnMemberConnected(RoomMember member, DateTimeOffset now)
    {
        if (member.IsOwner)
        {
            OwnerHandoffDueAtUtc = null;
        }
        else if (_members.Any(owner => owner.IsOwner && owner.IsConnected))
        {
            OwnerHandoffDueAtUtc = null;
        }

        Touch(now);
    }

    private void EnsureOwner(Guid guestSessionId)
    {
        if (FindMember(guestSessionId) is not { IsOwner: true, IsConnected: true })
        {
            throw new RoomRuleViolationException("Only the connected room owner can manage this room.");
        }
    }

    private RoomMember FindActiveMember(Guid guestSessionId) => FindMember(guestSessionId) is { IsConnected: true } member
        ? member
        : throw new RoomRuleViolationException("Guest is not a connected member of this room.");

    private void EnsureRoomOpen()
    {
        if (EndedAtUtc is not null)
        {
            throw new RoomRuleViolationException("This room has ended.");
        }
    }

    private void EndIfEmpty(DateTimeOffset now)
    {
        if (ConnectedMemberCount == 0 && _members.All(member => member.IsRemoved))
        {
            EndedAtUtc ??= now;
        }
    }

    private void Touch(DateTimeOffset now) => LastActivityAtUtc = now;

    private static string NormalizeCode(string code)
    {
        var normalized = code.Trim().ToUpperInvariant();
        if (normalized.Length != 6 || normalized.Any(character => !char.IsAsciiLetterOrDigit(character)))
        {
            throw new RoomRuleViolationException("Room code must contain 6 letters or numbers.");
        }

        return normalized;
    }

    private static string NormalizeRoomName(string name)
    {
        var normalized = name.Trim();
        if (normalized.Length is < 3 or > 48)
        {
            throw new RoomRuleViolationException("Room name must be between 3 and 48 characters.");
        }

        return normalized;
    }

    private static int ValidateCapacity(int capacity) => AllowedCapacities.Contains(capacity)
        ? capacity
        : throw new RoomRuleViolationException("Room capacity must be 2, 3, 4, 5, 6, or 8.");

    private static int ValidatePieceCount(int pieceCount) => AllowedPieceCounts.Contains(pieceCount)
        ? pieceCount
        : throw new RoomRuleViolationException("Piece count must be 48, 96, 192, or 384.");

    private static string NormalizeImagePreset(string imagePreset)
    {
        var normalized = imagePreset.Trim();
        if (normalized.Length is < 1 or > 64)
        {
            throw new RoomRuleViolationException("A valid image preset is required.");
        }

        var isPreset = normalized is "forest" or "coast" or "garden";
        var hasValidUpload = normalized.StartsWith("upload-", StringComparison.Ordinal) &&
            normalized.Length is 43 or 44 &&
            Guid.TryParseExact(normalized.AsSpan(7, 32), "N", out _) &&
            (normalized.EndsWith("-jpg", StringComparison.Ordinal) ||
             normalized.EndsWith("-png", StringComparison.Ordinal) ||
             normalized.EndsWith("-webp", StringComparison.Ordinal));
        if (!isPreset && !hasValidUpload)
            throw new RoomRuleViolationException("A supported puzzle image is required.");

        return normalized;
    }
}

public sealed record RoomLifecycleChanges(
    IReadOnlyList<Guid> RemovedMemberIds,
    Guid? NewOwnerMemberId,
    DateTimeOffset? EndedAtUtc);
