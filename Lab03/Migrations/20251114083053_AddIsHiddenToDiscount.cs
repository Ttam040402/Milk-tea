using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lab03.Migrations
{
    /// <inheritdoc />
    public partial class AddIsHiddenToDiscount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsHidden",
                table: "Discounts",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsHidden",
                table: "Discounts");
        }
    }
}
