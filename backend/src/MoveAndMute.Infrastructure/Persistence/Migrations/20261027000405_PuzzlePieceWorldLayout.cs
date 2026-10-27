using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PuzzlePieceWorldLayout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "OriginX",
                table: "puzzle_pieces",
                type: "double precision",
                precision: 8,
                scale: 3,
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "OriginY",
                table: "puzzle_pieces",
                type: "double precision",
                precision: 8,
                scale: 3,
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "Path",
                table: "puzzle_pieces",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OriginX",
                table: "puzzle_pieces");

            migrationBuilder.DropColumn(
                name: "OriginY",
                table: "puzzle_pieces");

            migrationBuilder.DropColumn(
                name: "Path",
                table: "puzzle_pieces");
        }
    }
}
