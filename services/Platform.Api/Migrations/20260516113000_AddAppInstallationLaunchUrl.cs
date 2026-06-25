using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Platform.Api.Data;

#nullable disable

namespace Platform.Api.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20260516113000_AddAppInstallationLaunchUrl")]
    public partial class AddAppInstallationLaunchUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE app_installations
                ADD COLUMN IF NOT EXISTS launch_url character varying(1000) NOT NULL DEFAULT '';
                """);

            migrationBuilder.Sql("""
                UPDATE app_installations AS installation
                SET launch_url = COALESCE(NULLIF(installation.launch_url, ''), app.remote_entry_url)
                FROM app_catalog_items AS app
                WHERE installation.app_catalog_item_id = app.id;
                """);

            migrationBuilder.Sql("""
                ALTER TABLE app_installations
                ALTER COLUMN launch_url DROP DEFAULT;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "launch_url",
                table: "app_installations");
        }
    }
}
