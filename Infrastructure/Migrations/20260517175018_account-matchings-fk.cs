using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_Platform_API.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class accountmatchingsfk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountMatchings_Users_MatchedById",
                table: "AccountMatchings");

            migrationBuilder.DropIndex(
                name: "IX_AccountMatchings_MatchedById",
                table: "AccountMatchings");

            migrationBuilder.DropColumn(
                name: "MatchedById",
                table: "AccountMatchings");

            migrationBuilder.CreateIndex(
                name: "IX_AccountMatchings_MatchedByUserId",
                table: "AccountMatchings",
                column: "MatchedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountMatchings_Users_MatchedByUserId",
                table: "AccountMatchings",
                column: "MatchedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountMatchings_Users_MatchedByUserId",
                table: "AccountMatchings");

            migrationBuilder.DropIndex(
                name: "IX_AccountMatchings_MatchedByUserId",
                table: "AccountMatchings");

            migrationBuilder.AddColumn<int>(
                name: "MatchedById",
                table: "AccountMatchings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_AccountMatchings_MatchedById",
                table: "AccountMatchings",
                column: "MatchedById");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountMatchings_Users_MatchedById",
                table: "AccountMatchings",
                column: "MatchedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
