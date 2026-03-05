namespace HotDesk.Server.DTOs;

public class DeskRequest
{
    public int RoomId { get; set; }
    public int Number { get; set; }
    public bool HasMonitor { get; set; }
    public string MonitorSize { get; set; } = "24";
    public int MonitorCount { get; set; } = 1;
    public bool HasHeadphones { get; set; }
    public bool HasStandingDesk { get; set; }
    public string? Notes { get; set; }
}

public class DeskResponse
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public int BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public int Number { get; set; }
    public bool HasMonitor { get; set; }
    public string MonitorSize { get; set; } = "24";
    public int MonitorCount { get; set; } = 1;
    public bool HasHeadphones { get; set; }
    public bool HasStandingDesk { get; set; }
    public string? Notes { get; set; }
    public bool IsBooked { get; set; }
    public bool IsBookedPartially { get; set; }
    public long? BookedByUserId { get; set; }
    public string? BookedByUserName { get; set; }
    public List<TimeSlot> BookedSlots { get; set; } = new();
    public List<TimeSlot> AvailableSlots { get; set; } = new();
}

public class TimeSlot
{
    public string Start { get; set; } = string.Empty;
    public string End { get; set; } = string.Empty;
}
