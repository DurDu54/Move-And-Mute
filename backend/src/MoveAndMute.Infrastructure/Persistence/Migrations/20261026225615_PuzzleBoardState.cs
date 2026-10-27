using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PuzzleBoardState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "puzzle_boards",
                columns: table => new
                {
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    Geometry = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PieceCount = table.Column<int>(type: "integer", nullable: false),
                    PlacedCount = table.Column<int>(type: "integer", nullable: false),
                    StateVersion = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_puzzle_boards", x => x.RoomId);
                    table.ForeignKey(
                        name: "FK_puzzle_boards_puzzle_rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "puzzle_rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "puzzle_pieces",
                columns: table => new
                {
                    PieceIndex = table.Column<int>(type: "integer", nullable: false),
                    PuzzleRoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    X = table.Column<double>(type: "double precision", precision: 8, scale: 6, nullable: false),
                    Y = table.Column<double>(type: "double precision", precision: 8, scale: 6, nullable: false),
                    IsOnBoard = table.Column<bool>(type: "boolean", nullable: false),
                    IsPlaced = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_puzzle_pieces", x => new { x.PuzzleRoomId, x.PieceIndex });
                    table.ForeignKey(
                        name: "FK_puzzle_pieces_puzzle_boards_PuzzleRoomId",
                        column: x => x.PuzzleRoomId,
                        principalTable: "puzzle_boards",
                        principalColumn: "RoomId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "puzzle_pieces");

            migrationBuilder.DropTable(
                name: "puzzle_boards");
        }
    }
}
