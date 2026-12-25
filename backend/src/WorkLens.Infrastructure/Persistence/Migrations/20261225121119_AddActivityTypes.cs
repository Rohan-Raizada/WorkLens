using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkLens.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddActivityTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActivityTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Code = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Bucket = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    DefaultWorkCategoryId = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    CountsAsWork = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Mandatory = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    NonBillable = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    DefaultDurationMinutes = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    ActiveMarker = table.Column<int>(type: "int", nullable: true, computedColumnSql: "CASE WHEN `IsDeleted` = 0 THEN 1 END", stored: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime(3)", precision: 3, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime(3)", precision: 3, nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    RowVersion = table.Column<byte[]>(type: "binary(16)", fixedLength: true, maxLength: 16, nullable: false),
                    IsDeleted = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    DeletedUtc = table.Column<DateTime>(type: "datetime(3)", precision: 3, nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActivityTypes_WorkCategories_DefaultWorkCategoryId",
                        column: x => x.DefaultWorkCategoryId,
                        principalTable: "WorkCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityTypes_Code_ActiveMarker",
                table: "ActivityTypes",
                columns: new[] { "Code", "ActiveMarker" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivityTypes_DefaultWorkCategoryId",
                table: "ActivityTypes",
                column: "DefaultWorkCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityTypes_Name_ActiveMarker",
                table: "ActivityTypes",
                columns: new[] { "Name", "ActiveMarker" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityTypes");
        }
    }
}
