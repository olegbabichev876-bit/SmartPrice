using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPrice.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddProductGroupId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProductGroupId",
                table: "TrackedItems",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProductGroupId",
                table: "TrackedItems");
        }
    }
}
