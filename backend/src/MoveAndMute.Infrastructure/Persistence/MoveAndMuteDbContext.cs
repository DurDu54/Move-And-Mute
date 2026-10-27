using Microsoft.EntityFrameworkCore;
using MoveAndMute.Domain.Rooms;
using MoveAndMute.Domain.Puzzle;

namespace MoveAndMute.Infrastructure.Persistence;

public sealed class MoveAndMuteDbContext(DbContextOptions<MoveAndMuteDbContext> options)
    : DbContext(options)
{
    public DbSet<PuzzleRoom> PuzzleRooms => Set<PuzzleRoom>();
    public DbSet<RoomMember> RoomMembers => Set<RoomMember>();
    public DbSet<GuestSession> GuestSessions => Set<GuestSession>();
    public DbSet<RoomChatMessage> RoomChatMessages => Set<RoomChatMessage>();
    public DbSet<PuzzleBoard> PuzzleBoards => Set<PuzzleBoard>();
    public DbSet<PuzzlePieceState> PuzzlePieces => Set<PuzzlePieceState>();
    public DbSet<TrafficAccessLog> TrafficAccessLogs => Set<TrafficAccessLog>();
    public DbSet<DataLog> DataLogs => Set<DataLog>();
    public DbSet<PuzzleImageAsset> PuzzleImageAssets => Set<PuzzleImageAsset>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MoveAndMuteDbContext).Assembly);
    }
}
