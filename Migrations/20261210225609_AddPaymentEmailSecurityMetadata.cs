using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace REAL_ESTATE_CLEAN.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentEmailSecurityMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EmailVerifiedAtUtc",
                table: "Users",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerifiedEmail",
                table: "Users",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContractRecipientEmail",
                table: "PaymentOrders",
                type: "TEXT",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ContractRecipientVerifiedAtUtc",
                table: "PaymentOrders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentEnvironment",
                table: "PaymentOrders",
                type: "TEXT",
                maxLength: 16,
                nullable: false,
                defaultValue: "Unknown");

            migrationBuilder.AddColumn<string>(
                name: "PaymentEnvironment",
                table: "PaymentCheckoutSessions",
                type: "TEXT",
                maxLength: 16,
                nullable: false,
                defaultValue: "Unknown");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailVerifiedAtUtc",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "VerifiedEmail",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ContractRecipientEmail",
                table: "PaymentOrders");

            migrationBuilder.DropColumn(
                name: "ContractRecipientVerifiedAtUtc",
                table: "PaymentOrders");

            migrationBuilder.DropColumn(
                name: "PaymentEnvironment",
                table: "PaymentOrders");

            migrationBuilder.DropColumn(
                name: "PaymentEnvironment",
                table: "PaymentCheckoutSessions");
        }
    }
}
