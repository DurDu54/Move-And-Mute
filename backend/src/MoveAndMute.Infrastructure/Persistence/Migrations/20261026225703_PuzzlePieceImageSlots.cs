using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PuzzlePieceImageSlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ImageSlot",
                table: "puzzle_pieces",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "TrayX",
                table: "puzzle_pieces",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "TrayY",
                table: "puzzle_pieces",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.CreateIndex(
                name: "IX_puzzle_pieces_PuzzleRoomId_ImageSlot",
                table: "puzzle_pieces",
                columns: new[] { "PuzzleRoomId", "ImageSlot" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_puzzle_pieces_PuzzleRoomId_ImageSlot",
                table: "puzzle_pieces");

            migrationBuilder.DropColumn(
                name: "ImageSlot",
                table: "puzzle_pieces");

            migrationBuilder.DropColumn(
                name: "TrayX",
                table: "puzzle_pieces");

            migrationBuilder.DropColumn(
                name: "TrayY",
                table: "puzzle_pieces");
        }
    }
}
