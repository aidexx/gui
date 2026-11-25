using MvcRental.Models.Rentals;
using System.ComponentModel.DataAnnotations;

namespace MvcRental.Models.Catalog
{
    public class EquipmentUnit
    {
        public int Id { get; set; }

        public int EquipmentId { get; set; }

        /// <summary>Number of the unit within its batch (1, 2, 3, ...).</summary>
        [Range(1, int.MaxValue)]
        public int UnitNumber { get; set; }

        public UnitStatus Status { get; set; } = UnitStatus.Available;

        /// <summary>Where the unit currently is. Null while the unit is rented out.</summary>
        public int? CurrentLocationId { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public Equipment Equipment { get; set; } = null!;
        public RentalLocation? CurrentLocation { get; set; }
        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
        public ICollection<EquipmentTransfer> Transfers { get; set; } = new List<EquipmentTransfer>();
    }
}
