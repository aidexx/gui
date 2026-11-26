namespace MvcRental.ViewModels;

public class LocationAvailabilityViewModel
{
    public int UnitId { get; set; }
    public int LocationId { get; set; }
    public string? LocationName { get; set; }
    public string? City { get; set; }
    public int AvailableUnits { get; set; }
}
