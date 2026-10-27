using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveAndMute.Infrastructure.Persistence;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MoveAndMuteDbContext))]
[Migration("20261027170000_PuzzleImageAssets")]
public partial class PuzzleImageAssets : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "puzzle_image_assets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                GuestSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                ContentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                UploadedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_puzzle_image_assets", x => x.Id);
                table.ForeignKey("FK_puzzle_image_assets_guest_sessions_GuestSessionId", x => x.GuestSessionId,
                    "guest_sessions", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_puzzle_image_assets_puzzle_rooms_RoomId", x => x.RoomId,
                    "puzzle_rooms", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_puzzle_image_assets_GuestSessionId", "puzzle_image_assets", "GuestSessionId");
        migrationBuilder.CreateIndex("IX_puzzle_image_assets_RoomId_UploadedAtUtc", "puzzle_image_assets", new[] { "RoomId", "UploadedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "puzzle_image_assets");
}
