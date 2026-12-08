using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Project_MVC.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFieldAndCoachPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Price",
                table: "Fields",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "Price",
                table: "Coaches",
                type: "float",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Price",
                table: "Fields");

            migrationBuilder.DropColumn(
                name: "Price",
                table: "Coaches");
        }
    }
}
