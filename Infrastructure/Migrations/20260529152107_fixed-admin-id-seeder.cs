using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_Platform_API.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class fixedadminidseeder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 999);

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "CreatedAt", "Email", "EmailVerifiedAt", "FirstName", "IsApproved", "LastName", "Password", "RoleId", "UpdatedAt" },
                values: new object[] { 10, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "admin@erp.com", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Admin", true, "SuperAdmin", "$2a$11$KkVf2mXk2Mv.8E.IfK54b.xW3P26E/iCqU7lOItF8bI7Wn1Bq23Gq", 1, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "CreatedAt", "Email", "EmailVerifiedAt", "FirstName", "IsApproved", "LastName", "Password", "RoleId", "UpdatedAt" },
                values: new object[] { 999, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "admin@erp.com", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Admin", true, "SuperAdmin", "$2a$11$KkVf2mXk2Mv.8E.IfK54b.xW3P26E/iCqU7lOItF8bI7Wn1Bq23Gq", 1, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });
        }
    }
}
