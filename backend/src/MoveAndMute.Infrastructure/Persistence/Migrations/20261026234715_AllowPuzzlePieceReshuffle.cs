using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowPuzzlePieceReshuffle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_puzzle_pieces_PuzzleRoomId_ImageSlot",
                table: "puzzle_pieces");

            migrationBuilder.CreateIndex(
                name: "IX_puzzle_pieces_PuzzleRoomId_ImageSlot",
                table: "puzzle_pieces",
                columns: new[] { "PuzzleRoomId", "ImageSlot" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_puzzle_pieces_PuzzleRoomId_ImageSlot",
                table: "puzzle_pieces");

            migrationBuilder.CreateIndex(
                name: "IX_puzzle_pieces_PuzzleRoomId_ImageSlot",
                table: "puzzle_pieces",
                columns: new[] { "PuzzleRoomId", "ImageSlot" },
                unique: true);
        }
    }
}
