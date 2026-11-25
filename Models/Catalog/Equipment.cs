using System.ComponentModel.DataAnnotations;

namespace MvcRental.Models.Catalog
{
    public class Equipment
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string InventoryNumber { get; set; } = null!;

        [Required, StringLength(1000)]
        public string Description { get; set; } = null!;

        [Required, StringLength(1000)]
        public string Name { get; set; } = null!;

        public int CategoryId { get; set; }

        [Range(1900, 2100)]
        public int YearOfPurchase { get; set; }

        [Range(0.01, 1000000)]
        public decimal PurchasePrice { get; set; }

        [Range(0.01, 1000000)]
        public decimal DailyRentalCost { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public EquipmentCategory Category { get; set; } = null!;
        public ICollection<EquipmentUnit> Units { get; set; } = new List<EquipmentUnit>();
    }
}
