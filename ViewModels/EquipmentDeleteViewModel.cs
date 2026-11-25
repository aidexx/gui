namespace MvcRental.ViewModels;

public class EquipmentDeleteViewModel
{
    public int Id { get; set; }
    public string? InventoryNumber { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public int UnitCount { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
