using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveAndMute.Domain.Rooms;

namespace MoveAndMute.Infrastructure.Persistence.Configurations;

internal sealed class RoomMemberConfiguration : IEntityTypeConfiguration<RoomMember>
{
    public void Configure(EntityTypeBuilder<RoomMember> builder)
    {
        builder.ToTable("room_members");
        builder.HasKey(member => member.Id);
        // IDs are created by the domain factory. Mark this explicitly so a new member
        // added to an already-tracked room is inserted, not treated as an existing row.
        builder.Property(member => member.Id).ValueGeneratedNever();
        builder.Property<Guid>("RoomId").IsRequired();
        builder.HasIndex("RoomId", nameof(RoomMember.GuestSessionId), nameof(RoomMember.JoinedAtUtc));
        builder.Property(member => member.DisplayName).HasMaxLength(24).IsRequired();
        builder.Property(member => member.VoiceStatus).HasConversion<string>().HasMaxLength(24)
            .HasDefaultValue(VoiceJoinStatus.NotRequested);
        builder.Property(member => member.WasKickedFromRoom).HasDefaultValue(false);
        builder.Property(member => member.RejoinStatus).HasConversion<string>().HasMaxLength(24)
            .HasDefaultValue(RoomRejoinStatus.None);
        builder.HasOne<GuestSession>().WithMany().HasForeignKey(member => member.GuestSessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
