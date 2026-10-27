using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveAndMute.Infrastructure.Persistence;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MoveAndMuteDbContext))]
[Migration("20261027150000_DataLogs")]
public partial class DataLogs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "data_logs",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", Npgsql.EntityFrameworkCore.PostgreSQL.Metadata.NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Level = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Category = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                EventId = table.Column<int>(type: "integer", nullable: false),
                Message = table.Column<string>(type: "text", nullable: false),
                Exception = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_data_logs", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_data_logs_Level_OccurredAtUtc",
            table: "data_logs",
            columns: new[] { "Level", "OccurredAtUtc" });
        migrationBuilder.CreateIndex(
            name: "IX_data_logs_OccurredAtUtc",
            table: "data_logs",
            column: "OccurredAtUtc");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "data_logs");
}
