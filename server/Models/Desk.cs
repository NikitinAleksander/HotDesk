namespace HotDesk.Server.Models;

public class Desk
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public int Number { get; set; }
    public bool HasMonitor { get; set; }
    public string MonitorSize { get; set; } = "24";
    public int MonitorCount { get; set; } = 1;
    public bool HasHeadphones { get; set; }
    public bool HasStandingDesk { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
}
