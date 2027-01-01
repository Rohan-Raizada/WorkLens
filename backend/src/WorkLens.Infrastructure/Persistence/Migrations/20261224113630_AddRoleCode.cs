using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkLens.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoleCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Roles",
                type: "varchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            // Rows that existed before this column need a distinct code before the unique index is built.
            migrationBuilder.Sql(
                "UPDATE `Roles` SET `Code` = CASE WHEN `IsSystemProtected` = 1 THEN 'system-administrator' " +
                "ELSE LOWER(REPLACE(TRIM(`Name`), ' ', '-')) END;");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Code_ActiveMarker",
                table: "Roles",
                columns: new[] { "Code", "ActiveMarker" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Roles_Code_ActiveMarker",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Roles");
        }
    }
}
