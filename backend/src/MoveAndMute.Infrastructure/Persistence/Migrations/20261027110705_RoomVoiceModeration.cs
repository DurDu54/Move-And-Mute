using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoomVoiceModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RejoinRequestedAtUtc",
                table: "room_members",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejoinStatus",
                table: "room_members",
                type: "character varying(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "None");

            migrationBuilder.AddColumn<string>(
                name: "VoiceStatus",
                table: "room_members",
                type: "character varying(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "NotRequested");

            migrationBuilder.AddColumn<bool>(
                name: "WasKickedFromRoom",
                table: "room_members",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RejoinRequestedAtUtc",
                table: "room_members");

            migrationBuilder.DropColumn(
                name: "RejoinStatus",
                table: "room_members");

            migrationBuilder.DropColumn(
                name: "VoiceStatus",
                table: "room_members");

            migrationBuilder.DropColumn(
                name: "WasKickedFromRoom",
                table: "room_members");
        }
    }
}
