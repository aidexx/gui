using MvcRental.Models.Account;
using MvcRental.Models.Catalog;
using System.ComponentModel.DataAnnotations;

namespace MvcRental.Models.Rentals
{
    public class EquipmentTransfer
    {
        public int Id { get; set; }

        public int EquipmentUnitId { get; set; }

        public int FromLocationId { get; set; }

        public int ToLocationId { get; set; }

        public DateTime TransferredAt { get; set; }

        [Required]
        public int PerformedByAdminId { get; set; }

        public EquipmentUnit EquipmentUnit { get; set; } = null!;
        public RentalLocation FromLocation { get; set; } = null!;
        public RentalLocation ToLocation { get; set; } = null!;
        public ApplicationUser PerformedByAdmin { get; set; } = null!;
    }
}
