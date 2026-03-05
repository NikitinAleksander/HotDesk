namespace HotDesk.Server.Models;

public class Equipment
{
    public int Id { get; set; }
    public int BuildingId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int TotalQuantity { get; set; }
    public bool IsActive { get; set; } = true;
}
