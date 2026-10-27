using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PuzzleGeometrySeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GeometrySeed",
                table: "puzzle_boards",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GeometrySeed",
                table: "puzzle_boards");
        }
    }
}
