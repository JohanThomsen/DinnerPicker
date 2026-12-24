using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DinnerPicker.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPickedRecipes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "picked_recipes",
                columns: table => new
                {
                    user_id = table.Column<string>(type: "text", nullable: false),
                    session_id = table.Column<long>(type: "bigint", nullable: false),
                    recipe_id = table.Column<long>(type: "bigint", nullable: false),
                    picked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    replaced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_picked_recipes", x => new { x.user_id, x.session_id, x.recipe_id });
                    table.ForeignKey(
                        name: "fk_picked_recipes_pick_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "pick_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_picked_recipes_recipes_recipe_id",
                        column: x => x.recipe_id,
                        principalTable: "recipes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_picked_recipes_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_picked_recipes_recipe_id",
                table: "picked_recipes",
                column: "recipe_id");

            migrationBuilder.CreateIndex(
                name: "ix_picked_recipes_session_id",
                table: "picked_recipes",
                column: "session_id");

            // The dinners chosen before this. When they were chosen was not kept, so they get the day of the session.
            migrationBuilder.Sql(
                """
                INSERT INTO picked_recipes (user_id, session_id, recipe_id, picked_at)
                SELECT p.user_id, s.id, s.chosen_recipe_id, s.created_at
                FROM pick_sessions s JOIN pick_participants p ON p.session_id = s.id
                WHERE s.chosen_recipe_id IS NOT NULL AND p.user_id IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "picked_recipes");
        }
    }
}
