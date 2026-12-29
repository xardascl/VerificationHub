using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VerificationHub.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCaseCreatedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "VerificationCases",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            migrationBuilder.Sql("""ALTER TABLE "VerificationCases" ALTER COLUMN "CreatedAt" DROP DEFAULT;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "VerificationCases");
        }
    }
}
