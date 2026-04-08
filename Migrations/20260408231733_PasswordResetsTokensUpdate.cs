using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_Platform_API.Migrations
{
    /// <inheritdoc />
    public partial class PasswordResetsTokensUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PasswordReset_Users_UserId",
                table: "PasswordReset");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PasswordReset",
                table: "PasswordReset");

            migrationBuilder.RenameTable(
                name: "PasswordReset",
                newName: "PasswordResets");

            migrationBuilder.RenameIndex(
                name: "IX_PasswordReset_UserId",
                table: "PasswordResets",
                newName: "IX_PasswordResets_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_PasswordReset_ResetToken",
                table: "PasswordResets",
                newName: "IX_PasswordResets_ResetToken");

            migrationBuilder.RenameIndex(
                name: "IX_PasswordReset_Id",
                table: "PasswordResets",
                newName: "IX_PasswordResets_Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PasswordResets",
                table: "PasswordResets",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PasswordResets_Users_UserId",
                table: "PasswordResets",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PasswordResets_Users_UserId",
                table: "PasswordResets");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PasswordResets",
                table: "PasswordResets");

            migrationBuilder.RenameTable(
                name: "PasswordResets",
                newName: "PasswordReset");

            migrationBuilder.RenameIndex(
                name: "IX_PasswordResets_UserId",
                table: "PasswordReset",
                newName: "IX_PasswordReset_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_PasswordResets_ResetToken",
                table: "PasswordReset",
                newName: "IX_PasswordReset_ResetToken");

            migrationBuilder.RenameIndex(
                name: "IX_PasswordResets_Id",
                table: "PasswordReset",
                newName: "IX_PasswordReset_Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PasswordReset",
                table: "PasswordReset",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PasswordReset_Users_UserId",
                table: "PasswordReset",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
