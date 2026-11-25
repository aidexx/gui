using System.ComponentModel.DataAnnotations;

namespace MvcRental.ViewModels
{
    public class LocationFormViewModel
    {
        public int Id { get; set; }   // 0 = create

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string City { get; set; } = string.Empty;
    }
}
