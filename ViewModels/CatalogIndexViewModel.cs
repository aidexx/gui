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
