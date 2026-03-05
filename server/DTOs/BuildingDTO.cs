namespace HotDesk.Server.DTOs;

public class BuildingRequest
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;
    public TimeSpan WorkStart { get; set; } = new TimeSpan(8, 0, 0);
    public TimeSpan WorkEnd { get; set; } = new TimeSpan(20, 0, 0);
}

public class BuildingResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;
    public string WorkStart { get; set; } = "08:00";
    public string WorkEnd { get; set; } = "20:00";
    public bool IsActive { get; set; }
    public int RoomsCount { get; set; }
    public int AvailableDesksToday { get; set; }
}
