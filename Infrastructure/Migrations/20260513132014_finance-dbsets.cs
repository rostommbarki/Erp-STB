using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ERP_Platform_API.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class financedbsets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Account_AccountPlan_AccountPlanId",
                table: "Account");

            migrationBuilder.DropForeignKey(
                name: "FK_Account_Account_ParentId",
                table: "Account");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountMatching_Account_AccountId",
                table: "AccountMatching");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountMatching_Users_MatchedById",
                table: "AccountMatching");

            migrationBuilder.DropForeignKey(
                name: "FK_Budget_Agencies_AgencyId",
                table: "Budget");

            migrationBuilder.DropForeignKey(
                name: "FK_Budget_Departments_DepartmentId",
                table: "Budget");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetAlert_Budget_BudgetId",
                table: "BudgetAlert");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetLine_Account_AccountId",
                table: "BudgetLine");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetLine_Budget_BudgetId",
                table: "BudgetLine");

            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntry_Users_PostedById",
                table: "JournalEntry");

            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntryLine_AccountMatching_MatchingId",
                table: "JournalEntryLine");

            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntryLine_Account_AccountId",
                table: "JournalEntryLine");

            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntryLine_JournalEntry_JournalEntryId",
                table: "JournalEntryLine");

            migrationBuilder.DropPrimaryKey(
                name: "PK_JournalEntryLine",
                table: "JournalEntryLine");

            migrationBuilder.DropPrimaryKey(
                name: "PK_JournalEntry",
                table: "JournalEntry");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetLine",
                table: "BudgetLine");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetAlert",
                table: "BudgetAlert");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Budget",
                table: "Budget");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AccountPlan",
                table: "AccountPlan");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AccountMatching",
                table: "AccountMatching");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Account",
                table: "Account");

            migrationBuilder.RenameTable(
                name: "JournalEntryLine",
                newName: "journalEntryLines");

            migrationBuilder.RenameTable(
                name: "JournalEntry",
                newName: "JournalEntries");

            migrationBuilder.RenameTable(
                name: "BudgetLine",
                newName: "BudgetLines");

            migrationBuilder.RenameTable(
                name: "BudgetAlert",
                newName: "BudgetAlerts");

            migrationBuilder.RenameTable(
                name: "Budget",
                newName: "Budgets");

            migrationBuilder.RenameTable(
                name: "AccountPlan",
                newName: "AccountPlans");

            migrationBuilder.RenameTable(
                name: "AccountMatching",
                newName: "AccountMatchings");

            migrationBuilder.RenameTable(
                name: "Account",
                newName: "Accounts");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntryLine_MatchingId",
                table: "journalEntryLines",
                newName: "IX_journalEntryLines_MatchingId");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntryLine_JournalEntryId",
                table: "journalEntryLines",
                newName: "IX_journalEntryLines_JournalEntryId");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntryLine_AccountId",
                table: "journalEntryLines",
                newName: "IX_journalEntryLines_AccountId");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntry_PostedById",
                table: "JournalEntries",
                newName: "IX_JournalEntries_PostedById");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetLine_BudgetId",
                table: "BudgetLines",
                newName: "IX_BudgetLines_BudgetId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetLine_AccountId",
                table: "BudgetLines",
                newName: "IX_BudgetLines_AccountId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetAlert_BudgetId",
                table: "BudgetAlerts",
                newName: "IX_BudgetAlerts_BudgetId");

            migrationBuilder.RenameIndex(
                name: "IX_Budget_DepartmentId",
                table: "Budgets",
                newName: "IX_Budgets_DepartmentId");

            migrationBuilder.RenameIndex(
                name: "IX_Budget_AgencyId",
                table: "Budgets",
                newName: "IX_Budgets_AgencyId");

            migrationBuilder.RenameIndex(
                name: "IX_AccountMatching_MatchedById",
                table: "AccountMatchings",
                newName: "IX_AccountMatchings_MatchedById");

            migrationBuilder.RenameIndex(
                name: "IX_AccountMatching_AccountId",
                table: "AccountMatchings",
                newName: "IX_AccountMatchings_AccountId");

            migrationBuilder.RenameIndex(
                name: "IX_Account_ParentId",
                table: "Accounts",
                newName: "IX_Accounts_ParentId");

            migrationBuilder.RenameIndex(
                name: "IX_Account_AccountPlanId_Code",
                table: "Accounts",
                newName: "IX_Accounts_AccountPlanId_Code");

            migrationBuilder.AddPrimaryKey(
                name: "PK_journalEntryLines",
                table: "journalEntryLines",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_JournalEntries",
                table: "JournalEntries",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetLines",
                table: "BudgetLines",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetAlerts",
                table: "BudgetAlerts",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Budgets",
                table: "Budgets",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AccountPlans",
                table: "AccountPlans",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AccountMatchings",
                table: "AccountMatchings",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Accounts",
                table: "Accounts",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "PeriodClosures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClosedByUserId = table.Column<int>(type: "integer", nullable: true),
                    ClosedById = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodClosures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PeriodClosures_Users_ClosedById",
                        column: x => x.ClosedById,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClosureChecklistItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PeriodClosureId = table.Column<int>(type: "integer", nullable: false),
                    StepName = table.Column<string>(type: "text", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedByUserId = table.Column<int>(type: "integer", nullable: true),
                    CompletedById = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClosureChecklistItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClosureChecklistItems_PeriodClosures_PeriodClosureId",
                        column: x => x.PeriodClosureId,
                        principalTable: "PeriodClosures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClosureChecklistItems_Users_CompletedById",
                        column: x => x.CompletedById,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClosureChecklistItems_CompletedById",
                table: "ClosureChecklistItems",
                column: "CompletedById");

            migrationBuilder.CreateIndex(
                name: "IX_ClosureChecklistItems_PeriodClosureId",
                table: "ClosureChecklistItems",
                column: "PeriodClosureId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodClosures_ClosedById",
                table: "PeriodClosures",
                column: "ClosedById");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountMatchings_Accounts_AccountId",
                table: "AccountMatchings",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountMatchings_Users_MatchedById",
                table: "AccountMatchings",
                column: "MatchedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_AccountPlans_AccountPlanId",
                table: "Accounts",
                column: "AccountPlanId",
                principalTable: "AccountPlans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Accounts_ParentId",
                table: "Accounts",
                column: "ParentId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetAlerts_Budgets_BudgetId",
                table: "BudgetAlerts",
                column: "BudgetId",
                principalTable: "Budgets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetLines_Accounts_AccountId",
                table: "BudgetLines",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetLines_Budgets_BudgetId",
                table: "BudgetLines",
                column: "BudgetId",
                principalTable: "Budgets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Budgets_Agencies_AgencyId",
                table: "Budgets",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Budgets_Departments_DepartmentId",
                table: "Budgets",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntries_Users_PostedById",
                table: "JournalEntries",
                column: "PostedById",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_journalEntryLines_AccountMatchings_MatchingId",
                table: "journalEntryLines",
                column: "MatchingId",
                principalTable: "AccountMatchings",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_journalEntryLines_Accounts_AccountId",
                table: "journalEntryLines",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_journalEntryLines_JournalEntries_JournalEntryId",
                table: "journalEntryLines",
                column: "JournalEntryId",
                principalTable: "JournalEntries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountMatchings_Accounts_AccountId",
                table: "AccountMatchings");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountMatchings_Users_MatchedById",
                table: "AccountMatchings");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_AccountPlans_AccountPlanId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Accounts_ParentId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetAlerts_Budgets_BudgetId",
                table: "BudgetAlerts");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetLines_Accounts_AccountId",
                table: "BudgetLines");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetLines_Budgets_BudgetId",
                table: "BudgetLines");

            migrationBuilder.DropForeignKey(
                name: "FK_Budgets_Agencies_AgencyId",
                table: "Budgets");

            migrationBuilder.DropForeignKey(
                name: "FK_Budgets_Departments_DepartmentId",
                table: "Budgets");

            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntries_Users_PostedById",
                table: "JournalEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_journalEntryLines_AccountMatchings_MatchingId",
                table: "journalEntryLines");

            migrationBuilder.DropForeignKey(
                name: "FK_journalEntryLines_Accounts_AccountId",
                table: "journalEntryLines");

            migrationBuilder.DropForeignKey(
                name: "FK_journalEntryLines_JournalEntries_JournalEntryId",
                table: "journalEntryLines");

            migrationBuilder.DropTable(
                name: "ClosureChecklistItems");

            migrationBuilder.DropTable(
                name: "PeriodClosures");

            migrationBuilder.DropPrimaryKey(
                name: "PK_journalEntryLines",
                table: "journalEntryLines");

            migrationBuilder.DropPrimaryKey(
                name: "PK_JournalEntries",
                table: "JournalEntries");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Budgets",
                table: "Budgets");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetLines",
                table: "BudgetLines");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetAlerts",
                table: "BudgetAlerts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Accounts",
                table: "Accounts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AccountPlans",
                table: "AccountPlans");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AccountMatchings",
                table: "AccountMatchings");

            migrationBuilder.RenameTable(
                name: "journalEntryLines",
                newName: "JournalEntryLine");

            migrationBuilder.RenameTable(
                name: "JournalEntries",
                newName: "JournalEntry");

            migrationBuilder.RenameTable(
                name: "Budgets",
                newName: "Budget");

            migrationBuilder.RenameTable(
                name: "BudgetLines",
                newName: "BudgetLine");

            migrationBuilder.RenameTable(
                name: "BudgetAlerts",
                newName: "BudgetAlert");

            migrationBuilder.RenameTable(
                name: "Accounts",
                newName: "Account");

            migrationBuilder.RenameTable(
                name: "AccountPlans",
                newName: "AccountPlan");

            migrationBuilder.RenameTable(
                name: "AccountMatchings",
                newName: "AccountMatching");

            migrationBuilder.RenameIndex(
                name: "IX_journalEntryLines_MatchingId",
                table: "JournalEntryLine",
                newName: "IX_JournalEntryLine_MatchingId");

            migrationBuilder.RenameIndex(
                name: "IX_journalEntryLines_JournalEntryId",
                table: "JournalEntryLine",
                newName: "IX_JournalEntryLine_JournalEntryId");

            migrationBuilder.RenameIndex(
                name: "IX_journalEntryLines_AccountId",
                table: "JournalEntryLine",
                newName: "IX_JournalEntryLine_AccountId");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntries_PostedById",
                table: "JournalEntry",
                newName: "IX_JournalEntry_PostedById");

            migrationBuilder.RenameIndex(
                name: "IX_Budgets_DepartmentId",
                table: "Budget",
                newName: "IX_Budget_DepartmentId");

            migrationBuilder.RenameIndex(
                name: "IX_Budgets_AgencyId",
                table: "Budget",
                newName: "IX_Budget_AgencyId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetLines_BudgetId",
                table: "BudgetLine",
                newName: "IX_BudgetLine_BudgetId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetLines_AccountId",
                table: "BudgetLine",
                newName: "IX_BudgetLine_AccountId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetAlerts_BudgetId",
                table: "BudgetAlert",
                newName: "IX_BudgetAlert_BudgetId");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_ParentId",
                table: "Account",
                newName: "IX_Account_ParentId");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_AccountPlanId_Code",
                table: "Account",
                newName: "IX_Account_AccountPlanId_Code");

            migrationBuilder.RenameIndex(
                name: "IX_AccountMatchings_MatchedById",
                table: "AccountMatching",
                newName: "IX_AccountMatching_MatchedById");

            migrationBuilder.RenameIndex(
                name: "IX_AccountMatchings_AccountId",
                table: "AccountMatching",
                newName: "IX_AccountMatching_AccountId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_JournalEntryLine",
                table: "JournalEntryLine",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_JournalEntry",
                table: "JournalEntry",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Budget",
                table: "Budget",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetLine",
                table: "BudgetLine",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetAlert",
                table: "BudgetAlert",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Account",
                table: "Account",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AccountPlan",
                table: "AccountPlan",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AccountMatching",
                table: "AccountMatching",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Account_AccountPlan_AccountPlanId",
                table: "Account",
                column: "AccountPlanId",
                principalTable: "AccountPlan",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Account_Account_ParentId",
                table: "Account",
                column: "ParentId",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountMatching_Account_AccountId",
                table: "AccountMatching",
                column: "AccountId",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountMatching_Users_MatchedById",
                table: "AccountMatching",
                column: "MatchedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Budget_Agencies_AgencyId",
                table: "Budget",
                column: "AgencyId",
                principalTable: "Agencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Budget_Departments_DepartmentId",
                table: "Budget",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetAlert_Budget_BudgetId",
                table: "BudgetAlert",
                column: "BudgetId",
                principalTable: "Budget",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetLine_Account_AccountId",
                table: "BudgetLine",
                column: "AccountId",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetLine_Budget_BudgetId",
                table: "BudgetLine",
                column: "BudgetId",
                principalTable: "Budget",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntry_Users_PostedById",
                table: "JournalEntry",
                column: "PostedById",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntryLine_AccountMatching_MatchingId",
                table: "JournalEntryLine",
                column: "MatchingId",
                principalTable: "AccountMatching",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntryLine_Account_AccountId",
                table: "JournalEntryLine",
                column: "AccountId",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntryLine_JournalEntry_JournalEntryId",
                table: "JournalEntryLine",
                column: "JournalEntryId",
                principalTable: "JournalEntry",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
