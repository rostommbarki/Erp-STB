using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ERP_Platform_API.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedPayrollRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SalaryComponentsJson",
                table: "Payslips",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SalaryStructureId",
                table: "Payslips",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalAllowances",
                table: "Payslips",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "SalaryStructureId",
                table: "Contracts",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PayrollRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MinThreshold = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MaxThreshold = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Ceiling = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    EffectiveFrom = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollRules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SalaryStructures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalaryStructures", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SalaryComponents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SalaryStructureId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    IsTaxable = table.Column<bool>(type: "boolean", nullable: false),
                    IsSubjectToCnss = table.Column<bool>(type: "boolean", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalaryComponents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SalaryComponents_SalaryStructures_SalaryStructureId",
                        column: x => x.SalaryStructureId,
                        principalTable: "SalaryStructures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "PayrollRules",
                columns: new[] { "Id", "Category", "Ceiling", "Code", "CreatedAt", "Description", "DisplayOrder", "EffectiveFrom", "EffectiveTo", "IsActive", "MaxThreshold", "MinThreshold", "Name", "UpdatedAt", "Value" },
                values: new object[,]
                {
                    { 1, 1, null, "CNSS_EMPLOYEE", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 1, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "CNSS Part Salariale", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.0918m },
                    { 2, 2, null, "CNSS_EMPLOYER", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 2, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "CNSS Part Patronale", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.1657m },
                    { 3, 3, null, "IRPP_TRANCHE_0", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 3, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, 5000m, 0m, "IRPP Tranche 0 (0-5000)", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.00m },
                    { 4, 3, null, "IRPP_TRANCHE_1", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 4, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, 20000m, 5000m, "IRPP Tranche 1 (5000-20000)", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.15m },
                    { 5, 3, null, "IRPP_TRANCHE_2", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 5, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, 30000m, 20000m, "IRPP Tranche 2 (20000-30000)", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.25m },
                    { 6, 3, null, "IRPP_TRANCHE_3", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 6, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, 50000m, 30000m, "IRPP Tranche 3 (30000-50000)", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.30m },
                    { 7, 3, null, "IRPP_TRANCHE_4", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 7, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, 50000m, "IRPP Tranche 4 (50000+)", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.35m },
                    { 8, 4, 2000m, "PROF_DEDUCTION", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 8, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "Déduction Professionnelle", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0.10m },
                    { 9, 5, null, "FAMILY_HEAD", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 9, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "Déduction Chef de Famille", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 300m },
                    { 10, 5, null, "FAMILY_CHILD_1", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 10, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "Déduction Enfant 1", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 100m },
                    { 11, 5, null, "FAMILY_CHILD_2", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 11, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "Déduction Enfant 2", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 100m },
                    { 12, 5, null, "FAMILY_CHILD_3", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 12, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "Déduction Enfant 3", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 100m },
                    { 13, 5, null, "FAMILY_CHILD_4", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 13, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "Déduction Enfant 4+", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 100m },
                    { 14, 6, null, "OVERTIME_WEEKDAY", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 14, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, null, "Taux Heures Sup (Semaine)", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1.25m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Contracts_SalaryStructureId",
                table: "Contracts",
                column: "SalaryStructureId");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryComponents_SalaryStructureId",
                table: "SalaryComponents",
                column: "SalaryStructureId");

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_SalaryStructures_SalaryStructureId",
                table: "Contracts",
                column: "SalaryStructureId",
                principalTable: "SalaryStructures",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_SalaryStructures_SalaryStructureId",
                table: "Contracts");

            migrationBuilder.DropTable(
                name: "PayrollRules");

            migrationBuilder.DropTable(
                name: "SalaryComponents");

            migrationBuilder.DropTable(
                name: "SalaryStructures");

            migrationBuilder.DropIndex(
                name: "IX_Contracts_SalaryStructureId",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "SalaryComponentsJson",
                table: "Payslips");

            migrationBuilder.DropColumn(
                name: "SalaryStructureId",
                table: "Payslips");

            migrationBuilder.DropColumn(
                name: "TotalAllowances",
                table: "Payslips");

            migrationBuilder.DropColumn(
                name: "SalaryStructureId",
                table: "Contracts");
        }
    }
}
