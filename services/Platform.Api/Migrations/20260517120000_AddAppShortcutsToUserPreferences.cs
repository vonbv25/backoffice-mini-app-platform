using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Platform.Api.Data;

#nullable disable

namespace Platform.Api.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20260517120000_AddAppShortcutsToUserPreferences")]
    public partial class AddAppShortcutsToUserPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_shortcut",
                table: "user_app_preferences",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "shortcut_sort_order",
                table: "user_app_preferences",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_app_preferences_user_shortcut_order",
                table: "user_app_preferences",
                columns: ["user_id", "is_shortcut", "shortcut_sort_order"]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_user_app_preferences_user_shortcut_order",
                table: "user_app_preferences");

            migrationBuilder.DropColumn(
                name: "is_shortcut",
                table: "user_app_preferences");

            migrationBuilder.DropColumn(
                name: "shortcut_sort_order",
                table: "user_app_preferences");
        }
    }
}
