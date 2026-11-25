using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MvcRental.Models.Account;
using MvcRental.Models.Catalog;
using MvcRental.Models.Rentals;
using System.Reflection.Emit;

namespace MvcRental.Data
{
    public class RentalDbContext : DbContext
    {
        public RentalDbContext(DbContextOptions<RentalDbContext> options)
            : base(options)
        {
        }

        public DbSet<RentalLocation> RentalLocations => Set<RentalLocation>();
        public DbSet<EquipmentCategory> EquipmentCategories => Set<EquipmentCategory>();
        public DbSet<Equipment> Equipment => Set<Equipment>();
        public DbSet<EquipmentUnit> EquipmentUnits => Set<EquipmentUnit>();
        public DbSet<Rental> Rentals => Set<Rental>();
        public DbSet<AccountTransaction> AccountTransactions => Set<AccountTransaction>();
        public DbSet<EquipmentTransfer> EquipmentTransfers => Set<EquipmentTransfer>();
        public DbSet<ApplicationUser> Users => Set<ApplicationUser>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // Identity tables


            builder.Entity<ApplicationUser>(e =>
            {
                e.HasKey(u => u.Id);
                e.Property(u => u.RowVersion).IsRowVersion();
                e.Property(u => u.IsAdmin).HasDefaultValue(false);
                e.Property(x => x.Balance).HasPrecision(18, 2).HasDefaultValue(0m);
            });

            builder.Entity<RentalLocation>(e =>
            {
                e.HasIndex(x => x.Name).IsUnique();
            });

            builder.Entity<EquipmentCategory>(e =>
            {
                e.HasIndex(x => x.Name).IsUnique();
            });

            builder.Entity<Equipment>(e =>
            {
                e.HasIndex(x => x.InventoryNumber).IsUnique();
                e.Property(x => x.PurchasePrice).HasPrecision(18, 2);
                e.Property(x => x.DailyRentalCost).HasPrecision(18, 2);

                e.HasOne(x => x.Category)
                    .WithMany(c => c.Equipment)
                    .HasForeignKey(x => x.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<EquipmentUnit>(e =>
            {
                e.HasIndex(x => new { x.EquipmentId, x.UnitNumber }).IsUnique();
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

                // Deleting an equipment entry deletes its units (blocked by Rentals/Transfer FKs if they have history).
                e.HasOne(x => x.Equipment)
                    .WithMany(q => q.Units)
                    .HasForeignKey(x => x.EquipmentId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.CurrentLocation)
                    .WithMany(l => l.Units)
                    .HasForeignKey(x => x.CurrentLocationId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Rental>(e =>
            {
                e.Property(x => x.DailyRate).HasPrecision(18, 2);
                e.Property(x => x.TotalCost).HasPrecision(18, 2);

                // A unit can have at most one open (not yet returned) rental.
                e.HasIndex(x => x.EquipmentUnitId)
                    .IsUnique()
                    .HasFilter("[ActualReturnDate] IS NULL");

                e.HasOne(x => x.User)
                    .WithMany(u => u.Rentals)
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.EquipmentUnit)
                    .WithMany(u => u.Rentals)
                    .HasForeignKey(x => x.EquipmentUnitId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.PickupLocation)
                    .WithMany()
                    .HasForeignKey(x => x.PickupLocationId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.ReturnLocation)
                    .WithMany()
                    .HasForeignKey(x => x.ReturnLocationId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<AccountTransaction>(e =>
            {
                e.Property(x => x.Amount).HasPrecision(18, 2);
                e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);

                e.HasOne(x => x.User)
                    .WithMany(u => u.Transactions)
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.PerformedByAdmin)
                    .WithMany()
                    .HasForeignKey(x => x.PerformedByAdminId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.Rental)
                    .WithMany()
                    .HasForeignKey(x => x.RentalId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<EquipmentTransfer>(e =>
            {
                e.HasOne(x => x.EquipmentUnit)
                    .WithMany(u => u.Transfers)
                    .HasForeignKey(x => x.EquipmentUnitId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.FromLocation)
                    .WithMany()
                    .HasForeignKey(x => x.FromLocationId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.ToLocation)
                    .WithMany()
                    .HasForeignKey(x => x.ToLocationId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.PerformedByAdmin)
                    .WithMany()
                    .HasForeignKey(x => x.PerformedByAdminId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}