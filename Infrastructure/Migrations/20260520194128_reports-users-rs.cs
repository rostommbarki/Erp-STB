using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_Platform_API.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class reportsusersrs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RegulatoryReports_Users_GeneratedById",
                table: "RegulatoryReports");

            migrationBuilder.DropIndex(
                name: "IX_RegulatoryReports_GeneratedById",
                table: "RegulatoryReports");

            migrationBuilder.DropColumn(
                name: "GeneratedById",
                table: "RegulatoryReports");

            migrationBuilder.CreateIndex(
                name: "IX_RegulatoryReports_GeneratedByUserId",
                table: "RegulatoryReports",
                column: "GeneratedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_RegulatoryReports_Users_GeneratedByUserId",
                table: "RegulatoryReports",
                column: "GeneratedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RegulatoryReports_Users_GeneratedByUserId",
                table: "RegulatoryReports");

            migrationBuilder.DropIndex(
                name: "IX_RegulatoryReports_GeneratedByUserId",
                table: "RegulatoryReports");

            migrationBuilder.AddColumn<int>(
                name: "GeneratedById",
                table: "RegulatoryReports",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_RegulatoryReports_GeneratedById",
                table: "RegulatoryReports",
                column: "GeneratedById");

            migrationBuilder.AddForeignKey(
                name: "FK_RegulatoryReports_Users_GeneratedById",
                table: "RegulatoryReports",
                column: "GeneratedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
