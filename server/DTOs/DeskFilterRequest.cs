namespace HotDesk.Server.DTOs;

public class DeskFilterRequest
{
    public DateTime? Date { get; set; }
    public int? RoomId { get; set; }
    public bool? HasMonitor { get; set; }
    public string? MonitorSize { get; set; }
    public int? MonitorCount { get; set; }
    public bool? HasHeadphones { get; set; }
    public bool? HasStandingDesk { get; set; }
}
