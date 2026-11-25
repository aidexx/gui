namespace MvcRental.ViewModels;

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
