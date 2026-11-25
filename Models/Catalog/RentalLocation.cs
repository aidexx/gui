using System.ComponentModel.DataAnnotations;

namespace MvcRental.Models.Catalog
{
    public class RentalLocation
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = null!;

        [Required, StringLength(200)]
        public string Address { get; set; } = null!;

        [Required, StringLength(100)]
        public string City { get; set; } = null!;

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        /// <summary>Units that are currently at this location.</summary>
        public ICollection<EquipmentUnit> Units { get; set; } = new List<EquipmentUnit>();
    }
}
