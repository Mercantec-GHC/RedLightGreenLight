using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RedLightGreenLight.Migrations
{
    /// <inheritdoc />
    public partial class RenameTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RoundResult_Player_PlayerId",
                table: "RoundResult");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RoundResult",
                table: "RoundResult");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Player",
                table: "Player");

            migrationBuilder.RenameTable(
                name: "RoundResult",
                newName: "RoundResults");

            migrationBuilder.RenameTable(
                name: "Player",
                newName: "Players");

            migrationBuilder.RenameIndex(
                name: "IX_RoundResult_PlayerId",
                table: "RoundResults",
                newName: "IX_RoundResults_PlayerId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RoundResults",
                table: "RoundResults",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Players",
                table: "Players",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_RoundResults_Players_PlayerId",
                table: "RoundResults",
                column: "PlayerId",
                principalTable: "Players",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RoundResults_Players_PlayerId",
                table: "RoundResults");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RoundResults",
                table: "RoundResults");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Players",
                table: "Players");

            migrationBuilder.RenameTable(
                name: "RoundResults",
                newName: "RoundResult");

            migrationBuilder.RenameTable(
                name: "Players",
                newName: "Player");

            migrationBuilder.RenameIndex(
                name: "IX_RoundResults_PlayerId",
                table: "RoundResult",
                newName: "IX_RoundResult_PlayerId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RoundResult",
                table: "RoundResult",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Player",
                table: "Player",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_RoundResult_Player_PlayerId",
                table: "RoundResult",
                column: "PlayerId",
                principalTable: "Player",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
