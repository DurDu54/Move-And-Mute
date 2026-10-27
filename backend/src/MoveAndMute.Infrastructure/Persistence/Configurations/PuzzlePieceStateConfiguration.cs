using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveAndMute.Domain.Puzzle;

namespace MoveAndMute.Infrastructure.Persistence.Configurations;

internal sealed class PuzzlePieceStateConfiguration : IEntityTypeConfiguration<PuzzlePieceState>
{
    public void Configure(EntityTypeBuilder<PuzzlePieceState> builder)
    {
        builder.ToTable("puzzle_pieces");
        builder.HasKey("PuzzleRoomId", nameof(PuzzlePieceState.PieceIndex));
        builder.Property<Guid>("PuzzleRoomId").IsRequired();
        builder.HasIndex("PuzzleRoomId", nameof(PuzzlePieceState.ImageSlot));
        builder.Property(piece => piece.Path).HasColumnType("text").HasDefaultValue(string.Empty);
        builder.Property(piece => piece.OriginX).HasPrecision(8, 3);
        builder.Property(piece => piece.OriginY).HasPrecision(8, 3);
        builder.Property(piece => piece.X).HasPrecision(10, 3);
        builder.Property(piece => piece.Y).HasPrecision(10, 3);
    }
}
