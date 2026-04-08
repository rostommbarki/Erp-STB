using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_Platform_API.Migrations
{
    /// <inheritdoc />
    public partial class SwitchToTokenNotOTP : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "OTP",
                table: "PasswordReset",
                newName: "ResetToken");

            migrationBuilder.RenameIndex(
                name: "IX_PasswordReset_OTP",
                table: "PasswordReset",
                newName: "IX_PasswordReset_ResetToken");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ResetToken",
                table: "PasswordReset",
                newName: "OTP");

            migrationBuilder.RenameIndex(
                name: "IX_PasswordReset_ResetToken",
                table: "PasswordReset",
                newName: "IX_PasswordReset_OTP");
        }
    }
}
