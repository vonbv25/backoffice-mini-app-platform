using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Platform.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddWidgetRegistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "widgets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    app_id = table.Column<Guid>(type: "uuid", nullable: false),
                    widget_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    remote_entry_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    module_scope = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    exposed_module = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    default_width = table.Column<int>(type: "integer", nullable: false),
                    default_height = table.Column<int>(type: "integer", nullable: false),
                    config_schema = table.Column<string>(type: "jsonb", nullable: false),
                    required_permission = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_widgets", x => x.id);
                    table.ForeignKey(
                        name: "fk_widgets_app_catalog_items_app_id",
                        column: x => x.app_id,
                        principalTable: "app_catalog_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_widgets_app_id_widget_key",
                table: "widgets",
                columns: new[] { "app_id", "widget_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_widgets_required_permission",
                table: "widgets",
                column: "required_permission");

            migrationBuilder.CreateIndex(
                name: "ix_widgets_status",
                table: "widgets",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "widgets");
        }
    }
}
