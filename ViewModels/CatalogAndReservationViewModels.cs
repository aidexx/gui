using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MvcRental.ViewModels;

// ---------- Catalog ----------

public class CatalogIndexViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public int? LocationId { get; set; }

    public List<SelectListItem> Categories { get; set; } = new();
    public List<SelectListItem> Locations { get; set; } = new();
    public List<CatalogItemViewModel> Items { get; set; } = new();
}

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

public class LocationAvailabilityViewModel
{
    public int LocationId { get; set; }
    public string? LocationName { get; set; }
    public string? City { get; set; }
    public int AvailableUnits { get; set; }
}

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

public class EquipmentFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(50), Display(Name = "Inventory number")]
    public string InventoryNumber { get; set; } = null!;

    [Required, StringLength(1000)]
    public string Description { get; set; } = null!;

    [Required, StringLength(1000)]
    public string Name { get; set; } = null!;

    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    /// <summary>Optional: type a new category name instead of choosing an existing one.</summary>
    [StringLength(100), Display(Name = "Or new category")]
    public string? NewCategoryName { get; set; }

    [Range(1900, 2100), Display(Name = "Year of purchase")]
    public int YearOfPurchase { get; set; } = DateTime.UtcNow.Year;

    [Range(0.01, 1000000), Display(Name = "Purchase price")]
    public decimal PurchasePrice { get; set; }

    [Range(0.01, 1000000), Display(Name = "Daily rental cost")]
    public decimal DailyRentalCost { get; set; }

    // Create only: how many units the batch contains and where they start.
    [Range(1, 1000)]
    public int Quantity { get; set; } = 1;

    [Display(Name = "Initial location")]
    public int? InitialLocationId { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public List<SelectListItem> Categories { get; set; } = new();
    public List<SelectListItem> Locations { get; set; } = new();
}

public class EquipmentDeleteViewModel
{
    public int Id { get; set; }
    public string? InventoryNumber { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public int UnitCount { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

// ---------- Reservations ----------

public class ReservationListViewModel
{
    public bool ShowUser { get; set; }
    public bool OnlyOpen { get; set; }
    public List<ReservationListItemViewModel> Items { get; set; } = new();
}

public class ReservationListItemViewModel
{
    public int Id { get; set; }
    public string? InventoryNumber { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public int UnitNumber { get; set; }
    public string? UserName { get; set; }
    public string? PickupLocationName { get; set; }
    public string? ReturnLocationName { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime PlannedReturnDate { get; set; }
    public DateTime? ActualReturnDate { get; set; }
    public decimal DailyRate { get; set; }
    public decimal TotalCost { get; set; }

    public bool IsOpen => ActualReturnDate == null;
}

public class CreateReservationViewModel
{
    public int EquipmentId { get; set; }

    // Display only (not required on POST).
    public string? InventoryNumber { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public decimal DailyRentalCost { get; set; }
    public decimal Balance { get; set; }

    [Display(Name = "Pickup location")]
    public int PickupLocationId { get; set; }

    [DataType(DataType.Date), Display(Name = "Planned return date")]
    public DateTime PlannedReturnDate { get; set; }

    /// <summary>Only locations that currently have a free unit of this equipment.</summary>
    public List<SelectListItem> Locations { get; set; } = new();
}

public class ReturnReservationViewModel
{
    public int Id { get; set; }

    // Display only (not required on POST).
    public string? InventoryNumber { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? PickupLocationName { get; set; }

    /// <summary>Defaults to the pickup location, but the user may choose another one.</summary>
    [Display(Name = "Return location")]
    public int ReturnLocationId { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public List<SelectListItem> Locations { get; set; } = new();
}
