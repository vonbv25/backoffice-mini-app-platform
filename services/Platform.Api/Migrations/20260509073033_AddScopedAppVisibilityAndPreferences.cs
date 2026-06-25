using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Platform.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddScopedAppVisibilityAndPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "app_visibility_scopes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    app_installation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    scope_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_app_visibility_scopes", x => x.id);
                    table.ForeignKey(
                        name: "fk_app_visibility_scopes_app_installations_app_installation_id",
                        column: x => x.app_installation_id,
                        principalTable: "app_installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_app_preferences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    app_catalog_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_app_preferences", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_app_preferences_app_catalog_items_app_catalog_item_id",
                        column: x => x.app_catalog_item_id,
                        principalTable: "app_catalog_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_app_preferences_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_app_visibility_scopes_app_installation_id_scope_type_scope_id",
                table: "app_visibility_scopes",
                columns: new[] { "app_installation_id", "scope_type", "scope_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_app_visibility_scopes_scope_type_scope_id",
                table: "app_visibility_scopes",
                columns: new[] { "scope_type", "scope_id" });

            migrationBuilder.CreateIndex(
                name: "ix_user_app_preferences_app_catalog_item_id",
                table: "user_app_preferences",
                column: "app_catalog_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_app_preferences_user_id_app_catalog_item_id",
                table: "user_app_preferences",
                columns: new[] { "user_id", "app_catalog_item_id" },
                unique: true);

            migrationBuilder.Sql("""
                CREATE EXTENSION IF NOT EXISTS pgcrypto;

                INSERT INTO app_visibility_scopes (
                    id,
                    app_installation_id,
                    scope_type,
                    scope_id,
                    created_at,
                    updated_at)
                SELECT
                    gen_random_uuid(),
                    id,
                    'BusinessUnit',
                    business_unit_id,
                    now(),
                    now()
                FROM app_installations;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "app_visibility_scopes");

            migrationBuilder.DropTable(
                name: "user_app_preferences");
        }
    }
}
