using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace restaurant_reservation_api.Migrations
{
    /// <inheritdoc />
    public partial class AddReservedSlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReservedSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TableId = table.Column<int>(type: "integer", nullable: false),
                    StartsAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    UserReservationId = table.Column<int>(type: "integer", nullable: true),
                    GuestReservationId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReservedSlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReservedSlots_GuestReservations_GuestReservationId",
                        column: x => x.GuestReservationId,
                        principalTable: "GuestReservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReservedSlots_Reservations_UserReservationId",
                        column: x => x.UserReservationId,
                        principalTable: "Reservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReservedSlots_Tables_TableId",
                        column: x => x.TableId,
                        principalTable: "Tables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReservedSlots_GuestReservationId",
                table: "ReservedSlots",
                column: "GuestReservationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReservedSlots_TableId_StartsAt",
                table: "ReservedSlots",
                columns: new[] { "TableId", "StartsAt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReservedSlots_UserReservationId",
                table: "ReservedSlots",
                column: "UserReservationId",
                unique: true);

            // Reservations made before this table existed. Of two that already share a table, only one gets the slot.
            migrationBuilder.Sql("""
                INSERT INTO "ReservedSlots" ("TableId", "StartsAt", "UserReservationId")
                SELECT "TableId", "ReservationDate", "Id" FROM "Reservations"
                ON CONFLICT DO NOTHING;

                INSERT INTO "ReservedSlots" ("TableId", "StartsAt", "GuestReservationId")
                SELECT "TableId", "ReservationDate", "Id" FROM "GuestReservations"
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReservedSlots");
        }
    }
}
