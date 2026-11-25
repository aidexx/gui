using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MvcRental.ViewModels;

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
