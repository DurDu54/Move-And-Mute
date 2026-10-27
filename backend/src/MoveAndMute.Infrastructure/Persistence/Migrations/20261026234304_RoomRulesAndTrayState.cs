using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoomRulesAndTrayState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPieceTrayOpen",
                table: "puzzle_rooms",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "NextPuzzleGeometry",
                table: "puzzle_rooms",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NextPuzzleImagePreset",
                table: "puzzle_rooms",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NextPuzzlePieceCount",
                table: "puzzle_rooms",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NextPuzzleShowPlacementGuides",
                table: "puzzle_rooms",
                type: "boolean",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE puzzle_rooms
                SET "NextPuzzleGeometry" = "Geometry",
                    "NextPuzzleImagePreset" = "ImagePreset",
                    "NextPuzzlePieceCount" = "PieceCount",
                    "NextPuzzleShowPlacementGuides" = "ShowPlacementGuides";
                """);

            migrationBuilder.AlterColumn<string>(
                name: "NextPuzzleGeometry",
                table: "puzzle_rooms",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NextPuzzleImagePreset",
                table: "puzzle_rooms",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "NextPuzzlePieceCount",
                table: "puzzle_rooms",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "NextPuzzleShowPlacementGuides",
                table: "puzzle_rooms",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPieceTrayOpen",
                table: "puzzle_rooms");

            migrationBuilder.DropColumn(
                name: "NextPuzzleGeometry",
                table: "puzzle_rooms");

            migrationBuilder.DropColumn(
                name: "NextPuzzleImagePreset",
                table: "puzzle_rooms");

            migrationBuilder.DropColumn(
                name: "NextPuzzlePieceCount",
                table: "puzzle_rooms");

            migrationBuilder.DropColumn(
                name: "NextPuzzleShowPlacementGuides",
                table: "puzzle_rooms");
        }
    }
}
