using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DinnerPicker.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPickSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pick_sessions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by_user_id = table.Column<string>(type: "text", nullable: true),
                    included_types = table.Column<string[]>(type: "text[]", nullable: false),
                    excluded_types = table.Column<string[]>(type: "text[]", nullable: false),
                    chosen_recipe_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pick_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_pick_sessions_recipes_chosen_recipe_id",
                        column: x => x.chosen_recipe_id,
                        principalTable: "recipes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pick_sessions_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "pick_participants",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    session_id = table.Column<long>(type: "bigint", nullable: false),
                    display_name = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    user_id = table.Column<string>(type: "text", nullable: true),
                    guest_token = table.Column<string>(type: "text", nullable: true),
                    is_creator = table.Column<bool>(type: "boolean", nullable: false),
                    joined_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pick_participants", x => x.id);
                    table.CheckConstraint("ck_pick_participants_user_or_guest", "num_nonnulls(user_id, guest_token) = 1");
                    table.ForeignKey(
                        name: "fk_pick_participants_pick_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "pick_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pick_participants_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pick_session_recipes",
                columns: table => new
                {
                    session_id = table.Column<long>(type: "bigint", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    recipe_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pick_session_recipes", x => new { x.session_id, x.position });
                    table.ForeignKey(
                        name: "fk_pick_session_recipes_pick_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "pick_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pick_session_recipes_recipes_recipe_id",
                        column: x => x.recipe_id,
                        principalTable: "recipes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pick_swipes",
                columns: table => new
                {
                    participant_id = table.Column<long>(type: "bigint", nullable: false),
                    recipe_id = table.Column<long>(type: "bigint", nullable: false),
                    liked = table.Column<bool>(type: "boolean", nullable: false),
                    swiped_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pick_swipes", x => new { x.participant_id, x.recipe_id });
                    table.ForeignKey(
                        name: "fk_pick_swipes_pick_participants_participant_id",
                        column: x => x.participant_id,
                        principalTable: "pick_participants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pick_swipes_recipes_recipe_id",
                        column: x => x.recipe_id,
                        principalTable: "recipes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pick_participants_session_id_guest_token",
                table: "pick_participants",
                columns: new[] { "session_id", "guest_token" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pick_participants_session_id_user_id",
                table: "pick_participants",
                columns: new[] { "session_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pick_participants_user_id",
                table: "pick_participants",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pick_session_recipes_recipe_id",
                table: "pick_session_recipes",
                column: "recipe_id");

            migrationBuilder.CreateIndex(
                name: "ix_pick_session_recipes_session_id_recipe_id",
                table: "pick_session_recipes",
                columns: new[] { "session_id", "recipe_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pick_sessions_chosen_recipe_id",
                table: "pick_sessions",
                column: "chosen_recipe_id");

            migrationBuilder.CreateIndex(
                name: "ix_pick_sessions_code",
                table: "pick_sessions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pick_sessions_created_by_user_id",
                table: "pick_sessions",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pick_swipes_recipe_id",
                table: "pick_swipes",
                column: "recipe_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pick_session_recipes");

            migrationBuilder.DropTable(
                name: "pick_swipes");

            migrationBuilder.DropTable(
                name: "pick_participants");

            migrationBuilder.DropTable(
                name: "pick_sessions");
        }
    }
}
