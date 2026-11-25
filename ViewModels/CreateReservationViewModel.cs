using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MvcRental.ViewModels;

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
