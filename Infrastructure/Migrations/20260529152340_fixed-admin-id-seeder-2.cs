using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_Platform_API.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class fixedadminidseeder2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountMatchings_Users_MatchedByUserId",
                table: "AccountMatchings");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountMatchings_Users_MatchedByUserId",
                table: "AccountMatchings",
                column: "MatchedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountMatchings_Users_MatchedByUserId",
                table: "AccountMatchings");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountMatchings_Users_MatchedByUserId",
                table: "AccountMatchings",
                column: "MatchedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
