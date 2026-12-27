using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using restaurant_reservation_api.Data;

#nullable disable

namespace restaurant_reservation.Migrations
{
    // The original file was never committed, so an empty database could not be migrated.
    // It keeps the original id because existing databases already list it as applied.
    [DbContext(typeof(RestaurantContext))]
    [Migration("20250723212729_AddGuestReservationTable")]
    public class RenameReservationsToReservation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_Reservations_CustomerId", table: "Reservations");
            migrationBuilder.DropIndex(name: "IX_Reservations_TableId", table: "Reservations");

            migrationBuilder.RenameTable(name: "Reservations", newName: "Reservation");

            migrationBuilder.CreateIndex(name: "IX_Reservation_CustomerId", table: "Reservation", column: "CustomerId");
            migrationBuilder.CreateIndex(name: "IX_Reservation_TableId", table: "Reservation", column: "TableId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_Reservation_CustomerId", table: "Reservation");
            migrationBuilder.DropIndex(name: "IX_Reservation_TableId", table: "Reservation");

            migrationBuilder.RenameTable(name: "Reservation", newName: "Reservations");

            migrationBuilder.CreateIndex(name: "IX_Reservations_CustomerId", table: "Reservations", column: "CustomerId");
            migrationBuilder.CreateIndex(name: "IX_Reservations_TableId", table: "Reservations", column: "TableId");
        }
    }
}
