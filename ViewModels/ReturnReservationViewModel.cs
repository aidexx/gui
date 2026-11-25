using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MvcRental.ViewModels;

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
