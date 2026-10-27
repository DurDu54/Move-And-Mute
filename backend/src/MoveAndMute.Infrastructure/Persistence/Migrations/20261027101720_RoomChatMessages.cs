using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveAndMute.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoomChatMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "room_chat_messages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderMemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuestSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Content = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_room_chat_messages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_room_chat_messages_guest_sessions_GuestSessionId",
                        column: x => x.GuestSessionId,
                        principalTable: "guest_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_room_chat_messages_puzzle_rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "puzzle_rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_room_chat_messages_GuestSessionId",
                table: "room_chat_messages",
                column: "GuestSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_room_chat_messages_RoomId_CreatedAtUtc",
                table: "room_chat_messages",
                columns: new[] { "RoomId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "room_chat_messages");
        }
    }
}
