namespace MvcRental.ViewModels
{
    public class LocationListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public int UnitCount { get; set; }
    }
}
