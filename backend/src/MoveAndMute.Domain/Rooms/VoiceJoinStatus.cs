namespace MoveAndMute.Domain.Rooms;

public enum VoiceJoinStatus
{
    NotRequested,
    PendingApproval,
    Approved
}

public enum RoomRejoinStatus
{
    None,
    PendingApproval,
    Approved,
    Rejected
}
