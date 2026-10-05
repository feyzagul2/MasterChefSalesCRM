using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MasterChefSalesCRM.Migrations
{
    /// <inheritdoc />
    public partial class AddIdeaSoftCustomerFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Customers",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailPermission",
                table: "Customers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "IdeaSoftLastLoginAt",
                table: "Customers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdeaSoftMemberGroup",
                table: "Customers",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdeaSoftMemberId",
                table: "Customers",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IdeaSoftPoints",
                table: "Customers",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "IdeaSoftRegisteredAt",
                table: "Customers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "KvkkApproved",
                table: "Customers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "PhonePermission",
                table: "Customers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SmsPermission",
                table: "Customers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "Customers",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "WhatsAppMarketingConsent",
                table: "Customers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Email",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "EmailPermission",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IdeaSoftLastLoginAt",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IdeaSoftMemberGroup",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IdeaSoftMemberId",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IdeaSoftPoints",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IdeaSoftRegisteredAt",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "KvkkApproved",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "PhonePermission",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "SmsPermission",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "WhatsAppMarketingConsent",
                table: "Customers");
        }
    }
}
