using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Neptuo.Recollections.Migrations;

#nullable disable

namespace Neptuo.Recollections.Entries.Migrations
{
    /// <inheritdoc />
    public partial class BeingFamilies : MigrationWithSchema<DataContext>
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Families",
                schema: Schema.Name,
                columns: table => new
                {
                    Id = table.Column<string>(maxLength: 36, nullable: false),
                    UserId = table.Column<string>(maxLength: 36, nullable: true),
                    Name = table.Column<string>(nullable: true),
                    Icon = table.Column<string>(nullable: true),
                    Created = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Families", x => x.Id);
                });

            migrationBuilder.AddColumn<string>(
                name: "FamilyId",
                table: "Beings",
                schema: Schema.Name,
                maxLength: 36,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Beings_FamilyId",
                table: "Beings",
                schema: Schema.Name,
                column: "FamilyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Beings_Families_FamilyId",
                table: "Beings",
                schema: Schema.Name,
                column: "FamilyId",
                principalTable: "Families",
                principalSchema: Schema.Name,
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Beings_Families_FamilyId",
                schema: Schema.Name,
                table: "Beings");

            migrationBuilder.DropIndex(
                name: "IX_Beings_FamilyId",
                schema: Schema.Name,
                table: "Beings");

            migrationBuilder.DropColumn(
                name: "FamilyId",
                schema: Schema.Name,
                table: "Beings");

            migrationBuilder.DropTable(
                name: "Families",
                schema: Schema.Name);
        }
    }
}
