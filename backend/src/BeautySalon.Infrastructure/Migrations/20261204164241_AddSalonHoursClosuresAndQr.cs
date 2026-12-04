using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeautySalon.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSalonHoursClosuresAndQr : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "pk_user_roles",
                table: "user_roles");

            migrationBuilder.AlterColumn<Guid>(
                name: "salon_id",
                table: "user_roles",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "category",
                table: "services",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "services",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "sort_order",
                table: "services",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "salons",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "email",
                table: "salons",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "free_cancellation_hours",
                table: "salons",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "salons",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "join_code",
                table: "salons",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "logo_url",
                table: "salons",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "max_advance_days",
                table: "salons",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "min_advance_minutes",
                table: "salons",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "slot_interval_minutes",
                table: "salons",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "user_id",
                table: "operators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "phone_number",
                table: "customers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<string>(
                name: "email",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AddColumn<DateTime>(
                name: "joined_at_utc",
                table: "customer_salons",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "customer_salons",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "cancelled_by_user_id",
                table: "appointments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "notes",
                table: "appointments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "appointments",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "pk_user_roles",
                table: "user_roles",
                column: "id");

            migrationBuilder.CreateTable(
                name: "salon_closures",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    salon_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    is_recurring_yearly = table.Column<bool>(type: "boolean", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_salon_closures", x => x.id);
                    table.ForeignKey(
                        name: "fk_salon_closures_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "salon_opening_hours",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    salon_id = table.Column<Guid>(type: "uuid", nullable: false),
                    day_of_week = table.Column<int>(type: "integer", nullable: false),
                    open_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    close_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    break_start_time = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    break_end_time = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_salon_opening_hours", x => x.id);
                    table.ForeignKey(
                        name: "fk_salon_opening_hours_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_user_id_role_id",
                table: "user_roles",
                columns: new[] { "user_id", "role_id" },
                unique: true,
                filter: "\"salon_id\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_user_id_role_id_salon_id",
                table: "user_roles",
                columns: new[] { "user_id", "role_id", "salon_id" },
                unique: true,
                filter: "\"salon_id\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_operators_user_id",
                table: "operators",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_salon_closures_salon_id",
                table: "salon_closures",
                column: "salon_id");

            migrationBuilder.CreateIndex(
                name: "ix_salon_opening_hours_salon_id",
                table: "salon_opening_hours",
                column: "salon_id");

            migrationBuilder.AddForeignKey(
                name: "fk_operators_users_user_id",
                table: "operators",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_operators_users_user_id",
                table: "operators");

            migrationBuilder.DropTable(
                name: "salon_closures");

            migrationBuilder.DropTable(
                name: "salon_opening_hours");

            migrationBuilder.DropPrimaryKey(
                name: "pk_user_roles",
                table: "user_roles");

            migrationBuilder.DropIndex(
                name: "ix_user_roles_user_id_role_id",
                table: "user_roles");

            migrationBuilder.DropIndex(
                name: "ix_user_roles_user_id_role_id_salon_id",
                table: "user_roles");

            migrationBuilder.DropIndex(
                name: "ix_operators_user_id",
                table: "operators");

            migrationBuilder.DropColumn(
                name: "category",
                table: "services");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "services");

            migrationBuilder.DropColumn(
                name: "sort_order",
                table: "services");

            migrationBuilder.DropColumn(
                name: "description",
                table: "salons");

            migrationBuilder.DropColumn(
                name: "email",
                table: "salons");

            migrationBuilder.DropColumn(
                name: "free_cancellation_hours",
                table: "salons");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "salons");

            migrationBuilder.DropColumn(
                name: "join_code",
                table: "salons");

            migrationBuilder.DropColumn(
                name: "logo_url",
                table: "salons");

            migrationBuilder.DropColumn(
                name: "max_advance_days",
                table: "salons");

            migrationBuilder.DropColumn(
                name: "min_advance_minutes",
                table: "salons");

            migrationBuilder.DropColumn(
                name: "slot_interval_minutes",
                table: "salons");

            migrationBuilder.DropColumn(
                name: "user_id",
                table: "operators");

            migrationBuilder.DropColumn(
                name: "joined_at_utc",
                table: "customer_salons");

            migrationBuilder.DropColumn(
                name: "source",
                table: "customer_salons");

            migrationBuilder.DropColumn(
                name: "cancelled_by_user_id",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "notes",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "source",
                table: "appointments");

            migrationBuilder.AlterColumn<Guid>(
                name: "salon_id",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "phone_number",
                table: "customers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "email",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "pk_user_roles",
                table: "user_roles",
                columns: new[] { "user_id", "role_id", "salon_id" });
        }
    }
}
