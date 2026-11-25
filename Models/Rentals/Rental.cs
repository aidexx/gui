using MvcRental.Models.Account;
using MvcRental.Models.Catalog;
using System.ComponentModel.DataAnnotations;

namespace MvcRental.Models.Rentals
{
    public class Rental
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        public int EquipmentUnitId { get; set; }

        public int PickupLocationId { get; set; }

        /// <summary>Set when the unit is returned. Defaults to the pickup location, but may differ.</summary>
        public int? ReturnLocationId { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime PlannedReturnDate { get; set; }

        /// <summary>Null while the unit has not been returned.</summary>
        public DateTime? ActualReturnDate { get; set; }

        /// <summary>Daily rental cost at the time of renting (the price in Equipment may change later).</summary>
        public decimal DailyRate { get; set; }

        /// <summary>Total amount charged to the user's account.</summary>
        public decimal TotalCost { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public ApplicationUser User { get; set; } = null!;
        public EquipmentUnit EquipmentUnit { get; set; } = null!;
        public RentalLocation PickupLocation { get; set; } = null!;
        public RentalLocation? ReturnLocation { get; set; }
    }
}
