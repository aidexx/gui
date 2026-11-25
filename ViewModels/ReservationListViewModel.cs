namespace MvcRental.ViewModels;

// ---------- Reservations ----------

public class ReservationListViewModel
{
    public bool ShowUser { get; set; }
    public bool OnlyOpen { get; set; }
    public List<ReservationListItemViewModel> Items { get; set; } = new();
}
