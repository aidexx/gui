using Microsoft.AspNetCore.Mvc.Rendering;

namespace MvcRental.ViewModels;

public class CatalogDetailsViewModel
{
    public int Id { get; set; }
    public string? InventoryNumber { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? CategoryName { get; set; }
    public int YearOfPurchase { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal DailyRentalCost { get; set; }
    public int TotalUnits { get; set; }

    public List<LocationAvailabilityViewModel> Availability { get; set; } = new();

    /// <summary>Filled only for administrators (used by the "add units" form).</summary>
    public List<SelectListItem> Locations { get; set; } = new();
}
