using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MoveAndMute.Infrastructure.Persistence.Configurations;

internal sealed class PuzzleImageAssetConfiguration : IEntityTypeConfiguration<PuzzleImageAsset>
{
    public void Configure(EntityTypeBuilder<PuzzleImageAsset> builder)
    {
        builder.ToTable("puzzle_image_assets");
        builder.HasKey(asset => asset.Id);
        builder.Property(asset => asset.ContentType).HasMaxLength(32).IsRequired();
        builder.Property(asset => asset.Sha256).HasMaxLength(64).IsRequired();
        builder.HasOne(asset => asset.Room).WithMany().HasForeignKey(asset => asset.RoomId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MoveAndMute.Domain.Rooms.GuestSession>().WithMany()
            .HasForeignKey(asset => asset.GuestSessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(asset => new { asset.RoomId, asset.UploadedAtUtc });
    }
}
