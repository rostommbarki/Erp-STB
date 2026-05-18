using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ERP_Platform_API.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class bctreports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReopenReason",
                table: "PeriodClosures",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReopenedAt",
                table: "PeriodClosures",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReopenedById",
                table: "PeriodClosures",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReopenedByUserId",
                table: "PeriodClosures",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AutoValidationDetail",
                table: "ClosureChecklistItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AutoValidationPassed",
                table: "ClosureChecklistItems",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "ClosureChecklistItems",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsAutoValidated",
                table: "ClosureChecklistItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "ClosureChecklistItems",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RegulatoryReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReportType = table.Column<int>(type: "integer", nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    GeneratedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GeneratedByUserId = table.Column<int>(type: "integer", nullable: false),
                    GeneratedById = table.Column<int>(type: "integer", nullable: false),
                    ContentHash = table.Column<string>(type: "text", nullable: false),
                    ReportDataJson = table.Column<string>(type: "text", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegulatoryReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegulatoryReports_Users_GeneratedById",
                        column: x => x.GeneratedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodClosures_ReopenedById",
                table: "PeriodClosures",
                column: "ReopenedById");

            migrationBuilder.CreateIndex(
                name: "IX_RegulatoryReports_GeneratedById",
                table: "RegulatoryReports",
                column: "GeneratedById");

            migrationBuilder.AddForeignKey(
                name: "FK_PeriodClosures_Users_ReopenedById",
                table: "PeriodClosures",
                column: "ReopenedById",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PeriodClosures_Users_ReopenedById",
                table: "PeriodClosures");

            migrationBuilder.DropTable(
                name: "RegulatoryReports");

            migrationBuilder.DropIndex(
                name: "IX_PeriodClosures_ReopenedById",
                table: "PeriodClosures");

            migrationBuilder.DropColumn(
                name: "ReopenReason",
                table: "PeriodClosures");

            migrationBuilder.DropColumn(
                name: "ReopenedAt",
                table: "PeriodClosures");

            migrationBuilder.DropColumn(
                name: "ReopenedById",
                table: "PeriodClosures");

            migrationBuilder.DropColumn(
                name: "ReopenedByUserId",
                table: "PeriodClosures");

            migrationBuilder.DropColumn(
                name: "AutoValidationDetail",
                table: "ClosureChecklistItems");

            migrationBuilder.DropColumn(
                name: "AutoValidationPassed",
                table: "ClosureChecklistItems");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "ClosureChecklistItems");

            migrationBuilder.DropColumn(
                name: "IsAutoValidated",
                table: "ClosureChecklistItems");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "ClosureChecklistItems");
        }
    }
}
