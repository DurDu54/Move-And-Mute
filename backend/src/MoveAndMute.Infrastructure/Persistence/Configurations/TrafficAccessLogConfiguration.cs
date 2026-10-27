using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MoveAndMute.Infrastructure.Persistence.Configurations;

internal sealed class TrafficAccessLogConfiguration : IEntityTypeConfiguration<TrafficAccessLog>
{
    public void Configure(EntityTypeBuilder<TrafficAccessLog> builder)
    {
        builder.ToTable("traffic_access_logs");
        builder.HasKey(log => log.Id);
        builder.Property(log => log.ClientIp).HasColumnType("inet");
        builder.Property(log => log.GuestTokenHash).HasMaxLength(64);
        builder.Property(log => log.Nickname).HasMaxLength(24);
        builder.Property(log => log.Service).HasMaxLength(16).IsRequired();
        builder.Property(log => log.Host).HasMaxLength(255).IsRequired();
        builder.Property(log => log.Method).HasMaxLength(16).IsRequired();
        builder.Property(log => log.RequestId).HasMaxLength(64).IsRequired();
        builder.HasIndex(log => log.OccurredAtUtc);
        builder.HasIndex(log => new { log.GuestTokenHash, log.OccurredAtUtc });
        builder.HasIndex(log => new { log.ClientIp, log.OccurredAtUtc });
    }
}
