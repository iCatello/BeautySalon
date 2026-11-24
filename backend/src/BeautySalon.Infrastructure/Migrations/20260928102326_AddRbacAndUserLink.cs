using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeautySalon.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRbacAndUserLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "technical_notes",
                table: "customers");

            migrationBuilder.AddColumn<Guid>(
                name: "user_id",
                table: "customers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_customers_user_id",
                table: "customers",
                column: "user_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_customers_users_user_id",
                table: "customers",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_customers_users_user_id",
                table: "customers");

            migrationBuilder.DropIndex(
                name: "ix_customers_user_id",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "user_id",
                table: "customers");

            migrationBuilder.AddColumn<string>(
                name: "technical_notes",
                table: "customers",
                type: "text",
                nullable: true);
        }
    }
}
