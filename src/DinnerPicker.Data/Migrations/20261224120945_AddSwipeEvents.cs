using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DinnerPicker.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSwipeEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "swipe_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    recipe_id = table.Column<long>(type: "bigint", nullable: false),
                    session_id = table.Column<long>(type: "bigint", nullable: true),
                    participant_id = table.Column<long>(type: "bigint", nullable: true),
                    liked = table.Column<bool>(type: "boolean", nullable: false),
                    swiped_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_swipe_events", x => x.id);
                    table.ForeignKey(
                        name: "fk_swipe_events_pick_participants_participant_id",
                        column: x => x.participant_id,
                        principalTable: "pick_participants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_swipe_events_pick_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "pick_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_swipe_events_recipes_recipe_id",
                        column: x => x.recipe_id,
                        principalTable: "recipes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_swipe_events_participant_id",
                table: "swipe_events",
                column: "participant_id");

            migrationBuilder.CreateIndex(
                name: "ix_swipe_events_recipe_id",
                table: "swipe_events",
                column: "recipe_id");

            migrationBuilder.CreateIndex(
                name: "ix_swipe_events_session_id",
                table: "swipe_events",
                column: "session_id");

            // The answers from before there was a history. Only the latest of each was kept.
            migrationBuilder.Sql(
                """
                INSERT INTO swipe_events (recipe_id, session_id, participant_id, liked, swiped_at)
                SELECT s.recipe_id, p.session_id, s.participant_id, s.liked, s.swiped_at
                FROM pick_swipes s JOIN pick_participants p ON p.id = s.participant_id
                ORDER BY s.swiped_at;
                """);

            migrationBuilder.Sql(
                """
                CREATE VIEW recipe_swipe_stats AS
                SELECT recipe_id,
                    count(*)::integer AS times_swiped,
                    (count(*) FILTER (WHERE liked))::integer AS likes,
                    (count(*) FILTER (WHERE NOT liked))::integer AS passes,
                    max(swiped_at) AS last_swiped_at
                FROM swipe_events
                GROUP BY recipe_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW recipe_swipe_stats;");

            migrationBuilder.DropTable(
                name: "swipe_events");
        }
    }
}
