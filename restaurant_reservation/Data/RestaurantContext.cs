using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using restaurant_reservation.Models;
using System.Reflection.Emit;

namespace restaurant_reservation_api.Data
{
    public class RestaurantContext : IdentityDbContext<AppUser, AppRole, int>
    {
        private const string SlotIndex = "IX_ReservedSlots_TableId_StartsAt";

        public RestaurantContext(DbContextOptions<RestaurantContext> options) : base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // The restaurant's own clock, not a moment in UTC.
            builder.Entity<UserReservation>().Property(r => r.ReservationDate).HasColumnType("timestamp without time zone");
            builder.Entity<GuestReservation>().Property(r => r.ReservationDate).HasColumnType("timestamp without time zone");

            builder.Entity<ReservedSlot>(slot =>
            {
                slot.Property(s => s.StartsAt).HasColumnType("timestamp without time zone");
                slot.HasIndex(s => new { s.TableId, s.StartsAt }).IsUnique().HasDatabaseName(SlotIndex);
                slot.HasOne<UserReservation>().WithOne(r => r.Slot)
                    .HasForeignKey<ReservedSlot>(s => s.UserReservationId).OnDelete(DeleteBehavior.Cascade);
                slot.HasOne<GuestReservation>().WithOne(r => r.Slot)
                    .HasForeignKey<ReservedSlot>(s => s.GuestReservationId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<AppRole>().HasData(
                new AppRole { Id = 1, Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "abc" },
                new AppRole { Id = 2, Name = "Customer", NormalizedName = "CUSTOMER", ConcurrencyStamp = "def" }
            );
        }

        /// <summary>Returns false when another reservation has the table at that hour.</summary>
        public bool TrySaveReservation()
        {
            try
            {
                SaveChanges();
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: SlotIndex })
            {
                // Otherwise the next save would try to insert the rejected rows again.
                foreach (var entry in ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
                {
                    entry.State = EntityState.Detached;
                }

                return false;
            }
        }

        public DbSet<Table> Tables { get; set; } = null!;
        public DbSet<UserReservation> Reservations { get; set; } = null!;
        public DbSet<GuestReservation> GuestReservations { get; set; } = null!;
        public DbSet<ReservedSlot> ReservedSlots { get; set; } = null!;
        public DbSet<Food> Foods { get; set; } = null!;
        public DbSet<Drink> Drinks { get; set; } = null!;
        public DbSet<Menu> Menus { get; set; } = null!;

        
    }
}
