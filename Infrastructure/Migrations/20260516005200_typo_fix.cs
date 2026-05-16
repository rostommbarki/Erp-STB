using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_Platform_API.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class typo_fix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_journalEntryLines_AccountMatchings_MatchingId",
                table: "journalEntryLines");

            migrationBuilder.DropForeignKey(
                name: "FK_journalEntryLines_Accounts_AccountId",
                table: "journalEntryLines");

            migrationBuilder.DropForeignKey(
                name: "FK_journalEntryLines_JournalEntries_JournalEntryId",
                table: "journalEntryLines");

            migrationBuilder.DropPrimaryKey(
                name: "PK_journalEntryLines",
                table: "journalEntryLines");

            migrationBuilder.RenameTable(
                name: "journalEntryLines",
                newName: "JournalEntryLines");

            migrationBuilder.RenameIndex(
                name: "IX_journalEntryLines_MatchingId",
                table: "JournalEntryLines",
                newName: "IX_JournalEntryLines_MatchingId");

            migrationBuilder.RenameIndex(
                name: "IX_journalEntryLines_JournalEntryId",
                table: "JournalEntryLines",
                newName: "IX_JournalEntryLines_JournalEntryId");

            migrationBuilder.RenameIndex(
                name: "IX_journalEntryLines_AccountId",
                table: "JournalEntryLines",
                newName: "IX_JournalEntryLines_AccountId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_JournalEntryLines",
                table: "JournalEntryLines",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntryLines_AccountMatchings_MatchingId",
                table: "JournalEntryLines",
                column: "MatchingId",
                principalTable: "AccountMatchings",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntryLines_Accounts_AccountId",
                table: "JournalEntryLines",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntryLines_JournalEntries_JournalEntryId",
                table: "JournalEntryLines",
                column: "JournalEntryId",
                principalTable: "JournalEntries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntryLines_AccountMatchings_MatchingId",
                table: "JournalEntryLines");

            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntryLines_Accounts_AccountId",
                table: "JournalEntryLines");

            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntryLines_JournalEntries_JournalEntryId",
                table: "JournalEntryLines");

            migrationBuilder.DropPrimaryKey(
                name: "PK_JournalEntryLines",
                table: "JournalEntryLines");

            migrationBuilder.RenameTable(
                name: "JournalEntryLines",
                newName: "journalEntryLines");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntryLines_MatchingId",
                table: "journalEntryLines",
                newName: "IX_journalEntryLines_MatchingId");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntryLines_JournalEntryId",
                table: "journalEntryLines",
                newName: "IX_journalEntryLines_JournalEntryId");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntryLines_AccountId",
                table: "journalEntryLines",
                newName: "IX_journalEntryLines_AccountId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_journalEntryLines",
                table: "journalEntryLines",
                column: "Id");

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
    }
}
