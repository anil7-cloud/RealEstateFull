using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace REAL_ESTATE_CLEAN.Migrations
{
    /// <inheritdoc />
    public partial class AddLegalAcceptances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "AK_PaymentOrders_Id_UserId",
                table: "PaymentOrders",
                columns: new[] { "Id", "UserId" },
                unique: true);

            migrationBuilder.CreateTable(
                name: "LegalAcceptances",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    PaymentOrderId = table.Column<long>(type: "INTEGER", nullable: false),
                    DocumentType = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    DocumentVersion = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    DocumentHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    DocumentContent = table.Column<string>(type: "TEXT", maxLength: 200000, nullable: false),
                    AcceptedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegalAcceptances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegalAcceptances_PaymentOrders_PaymentOrderId_UserId",
                        columns: x => new { x.PaymentOrderId, x.UserId },
                        principalTable: "PaymentOrders",
                        principalColumns: new[] { "Id", "UserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegalAcceptances_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LegalAcceptances_PaymentOrderId_DocumentType",
                table: "LegalAcceptances",
                columns: new[] { "PaymentOrderId", "DocumentType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegalAcceptances_PaymentOrderId_UserId",
                table: "LegalAcceptances",
                columns: new[] { "PaymentOrderId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_LegalAcceptances_UserId",
                table: "LegalAcceptances",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegalAcceptances");

            migrationBuilder.DropIndex(
                name: "AK_PaymentOrders_Id_UserId",
                table: "PaymentOrders");
        }
    }
}
