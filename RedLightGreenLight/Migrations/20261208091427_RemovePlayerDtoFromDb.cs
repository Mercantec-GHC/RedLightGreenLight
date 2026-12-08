using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedLightGreenLight.Migrations
{
    /// <inheritdoc />
    public partial class RemovePlayerDtoFromDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RoundResult_PlayerDto_PlayerId",
                table: "RoundResult");

            migrationBuilder.DropTable(
                name: "PlayerDto");

            migrationBuilder.CreateTable(
                name: "Player",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Player", x => x.Id);
                });

            migrationBuilder.AddForeignKey(
                name: "FK_RoundResult_Player_PlayerId",
                table: "RoundResult",
                column: "PlayerId",
                principalTable: "Player",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RoundResult_Player_PlayerId",
                table: "RoundResult");

            migrationBuilder.DropTable(
                name: "Player");

            migrationBuilder.CreateTable(
                name: "PlayerDto",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    EliminatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Rssi = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerDto", x => x.Id);
                });

            migrationBuilder.AddForeignKey(
                name: "FK_RoundResult_PlayerDto_PlayerId",
                table: "RoundResult",
                column: "PlayerId",
                principalTable: "PlayerDto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
