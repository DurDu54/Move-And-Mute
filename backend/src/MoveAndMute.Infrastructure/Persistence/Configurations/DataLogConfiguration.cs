using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MoveAndMute.Infrastructure.Persistence.Configurations;

internal sealed class DataLogConfiguration : IEntityTypeConfiguration<DataLog>
{
    public void Configure(EntityTypeBuilder<DataLog> builder)
    {
        builder.ToTable("data_logs");
        builder.HasKey(log => log.Id);
        builder.Property(log => log.Level).HasMaxLength(16).IsRequired();
        builder.Property(log => log.Category).HasMaxLength(256).IsRequired();
        builder.Property(log => log.Message).IsRequired();
        builder.Property(log => log.Exception);
        builder.HasIndex(log => log.OccurredAtUtc);
        builder.HasIndex(log => new { log.Level, log.OccurredAtUtc });
    }
}
