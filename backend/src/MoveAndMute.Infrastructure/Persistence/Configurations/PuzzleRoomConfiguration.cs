using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveAndMute.Domain.Rooms;

namespace MoveAndMute.Infrastructure.Persistence.Configurations;

internal sealed class PuzzleRoomConfiguration : IEntityTypeConfiguration<PuzzleRoom>
{
    public void Configure(EntityTypeBuilder<PuzzleRoom> builder)
    {
        builder.ToTable("puzzle_rooms");
        builder.HasKey(room => room.Id);
        builder.Property(room => room.Code).HasMaxLength(6).IsRequired();
        builder.HasIndex(room => room.Code).IsUnique();
        builder.Property(room => room.Name).HasMaxLength(48).IsRequired();
        builder.Property(room => room.ImagePreset).HasMaxLength(64).IsRequired();
        builder.Property(room => room.Visibility).HasConversion<string>().HasMaxLength(16);
        builder.Property(room => room.Geometry).HasConversion<string>().HasMaxLength(32);
        builder.Property(room => room.NextPuzzleGeometry).HasConversion<string>().HasMaxLength(32);
        builder.Property(room => room.NextPuzzleImagePreset).HasMaxLength(64).IsRequired();
        builder.Property(room => room.IsPieceTrayOpen).HasDefaultValue(true);
        builder.Property<uint>("xmin").IsRowVersion();
        builder.HasMany(room => room.Members).WithOne().HasForeignKey("RoomId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(room => room.Members).HasField("_members").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
