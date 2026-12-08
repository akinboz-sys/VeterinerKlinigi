using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Data.Migrations
{
    /// <inheritdoc />
    public partial class McpErisimAnahtari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "McpAnahtarOlusturma",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "McpAnahtarOzeti",
                table: "AspNetUsers",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_McpAnahtarOzeti",
                table: "AspNetUsers",
                column: "McpAnahtarOzeti",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_McpAnahtarOzeti",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "McpAnahtarOlusturma",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "McpAnahtarOzeti",
                table: "AspNetUsers");
        }
    }
}
