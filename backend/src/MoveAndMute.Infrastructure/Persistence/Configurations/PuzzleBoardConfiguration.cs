using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveAndMute.Domain.Puzzle;
using MoveAndMute.Domain.Rooms;

namespace MoveAndMute.Infrastructure.Persistence.Configurations;

internal sealed class PuzzleBoardConfiguration : IEntityTypeConfiguration<PuzzleBoard>
{
    public void Configure(EntityTypeBuilder<PuzzleBoard> builder)
    {
        builder.ToTable("puzzle_boards");
        builder.HasKey(board => board.RoomId);
        builder.Property(board => board.Geometry).HasConversion<string>().HasMaxLength(32);
        builder.Property(board => board.BoardX).HasPrecision(10, 3).HasDefaultValue(330);
        builder.Property(board => board.BoardY).HasPrecision(10, 3).HasDefaultValue(100);
        builder.Property(board => board.BoardWidth).HasPrecision(10, 3).HasDefaultValue(720);
        builder.Property(board => board.BoardHeight).HasPrecision(10, 3).HasDefaultValue(480);
        builder.Property(board => board.StateVersion).IsConcurrencyToken();
        builder.Property<uint>("xmin").IsRowVersion();
        builder.HasOne<PuzzleRoom>().WithOne().HasForeignKey<PuzzleBoard>(board => board.RoomId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(board => board.Pieces).WithOne().HasForeignKey("PuzzleRoomId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(board => board.Pieces).HasField("_pieces").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
