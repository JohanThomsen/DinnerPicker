using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DinnerPicker.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPickSessionRecipeCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "recipe_count",
                table: "pick_sessions",
                type: "integer",
                nullable: false,
                defaultValue: 25);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "recipe_count",
                table: "pick_sessions");
        }
    }
}
