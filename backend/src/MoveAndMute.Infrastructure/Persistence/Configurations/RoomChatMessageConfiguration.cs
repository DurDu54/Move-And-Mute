using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveAndMute.Domain.Rooms;

namespace MoveAndMute.Infrastructure.Persistence.Configurations;

internal sealed class RoomChatMessageConfiguration : IEntityTypeConfiguration<RoomChatMessage>
{
    public void Configure(EntityTypeBuilder<RoomChatMessage> builder)
    {
        builder.ToTable("room_chat_messages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).ValueGeneratedNever();
        builder.Property(message => message.DisplayName).HasMaxLength(24).IsRequired();
        builder.Property(message => message.Content).HasMaxLength(500).IsRequired();
        builder.HasIndex(message => new { message.RoomId, message.CreatedAtUtc });
        builder.HasOne<PuzzleRoom>().WithMany().HasForeignKey(message => message.RoomId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<GuestSession>().WithMany().HasForeignKey(message => message.GuestSessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
