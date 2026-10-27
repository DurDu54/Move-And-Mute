using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PuzzleBoardDimensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "BoardHeight",
                table: "puzzle_boards",
                type: "double precision",
                precision: 10,
                scale: 3,
                nullable: false,
                defaultValue: 480.0);

            migrationBuilder.AddColumn<double>(
                name: "BoardWidth",
                table: "puzzle_boards",
                type: "double precision",
                precision: 10,
                scale: 3,
                nullable: false,
                defaultValue: 720.0);

            migrationBuilder.AddColumn<double>(
                name: "BoardX",
                table: "puzzle_boards",
                type: "double precision",
                precision: 10,
                scale: 3,
                nullable: false,
                defaultValue: 330.0);

            migrationBuilder.AddColumn<double>(
                name: "BoardY",
                table: "puzzle_boards",
                type: "double precision",
                precision: 10,
                scale: 3,
                nullable: false,
                defaultValue: 100.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BoardHeight",
                table: "puzzle_boards");

            migrationBuilder.DropColumn(
                name: "BoardWidth",
                table: "puzzle_boards");

            migrationBuilder.DropColumn(
                name: "BoardX",
                table: "puzzle_boards");

            migrationBuilder.DropColumn(
                name: "BoardY",
                table: "puzzle_boards");
        }
    }
}
