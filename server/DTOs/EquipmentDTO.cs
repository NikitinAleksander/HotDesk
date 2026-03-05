namespace HotDesk.Server.DTOs;

public class EquipmentRequest
{
    public int BuildingId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int TotalQuantity { get; set; }
}

public class EquipmentResponse
{
    public int Id { get; set; }
    public int BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int TotalQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public bool IsActive { get; set; }
}
