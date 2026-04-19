using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_Platform_API.Migrations
{
    /// <inheritdoc />
    public partial class ReseedAdminUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 999,
                column: "LastName",
                value: "SuperAdmin");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 999,
                column: "LastName",
                value: "System");
        }
    }
}
