namespace MvcRental.ViewModels;

public class CatalogItemViewModel
{
    public int Id { get; set; }
    public string? InventoryNumber { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? CategoryName { get; set; }
    public int YearOfPurchase { get; set; }
    public decimal DailyRentalCost { get; set; }

    //public Lo

    /// <summary>All units of the batch that are not withdrawn.</summary>
    public int TotalUnits { get; set; }

    /// <summary>Units that can be rented now (at the selected location, if a location filter is set).</summary>
    public int AvailableUnits { get; set; }
}
