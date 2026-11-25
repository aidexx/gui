using System.ComponentModel.DataAnnotations;

namespace MvcRental.Models.Catalog
{
    public class EquipmentCategory
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = null!;

        public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
    }
}
