using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveAndMute.Infrastructure.Persistence;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MoveAndMuteDbContext))]
[Migration("20261027130000_TrafficAccessLogs")]
public partial class TrafficAccessLogs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "traffic_access_logs",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", Npgsql.EntityFrameworkCore.PostgreSQL.Metadata.NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ClientIp = table.Column<System.Net.IPAddress>(type: "inet", nullable: true),
                GuestTokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                Nickname = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: true),
                Service = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Host = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                DestinationPort = table.Column<int>(type: "integer", nullable: false),
                Method = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                StatusCode = table.Column<int>(type: "integer", nullable: false),
                ResponseBytes = table.Column<long>(type: "bigint", nullable: true),
                DurationMilliseconds = table.Column<long>(type: "bigint", nullable: false),
                RequestId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_traffic_access_logs", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_traffic_access_logs_ClientIp_OccurredAtUtc",
            table: "traffic_access_logs",
            columns: new[] { "ClientIp", "OccurredAtUtc" });
        migrationBuilder.CreateIndex(
            name: "IX_traffic_access_logs_GuestTokenHash_OccurredAtUtc",
            table: "traffic_access_logs",
            columns: new[] { "GuestTokenHash", "OccurredAtUtc" });
        migrationBuilder.CreateIndex(
            name: "IX_traffic_access_logs_OccurredAtUtc",
            table: "traffic_access_logs",
            column: "OccurredAtUtc");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "traffic_access_logs");
}
