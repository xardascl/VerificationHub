using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VerificationHub.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPassportDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PassportDocuments",
                columns: table => new
                {
                    CaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreationKey = table.Column<Guid>(type: "uuid", nullable: false),
                    CreationHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PassportSeries = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    PassportNumber = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    IssuedAt = table.Column<DateOnly>(type: "date", nullable: false),
                    IssuedBy = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    DivisionCode = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    Image = table.Column<byte[]>(type: "bytea", nullable: false),
                    Issues = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PassportDocuments", x => x.CaseId);
                    table.ForeignKey(
                        name: "FK_PassportDocuments_VerificationCases_CaseId",
                        column: x => x.CaseId,
                        principalTable: "VerificationCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PassportDocuments_CreationKey",
                table: "PassportDocuments",
                column: "CreationKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PassportDocuments");
        }
    }
}
