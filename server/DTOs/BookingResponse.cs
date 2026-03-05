namespace HotDesk.Server.DTOs;

public class BookingRequest
{
    public int DeskId { get; set; }
    public DateTime BookingDate { get; set; }
    public string StartTime { get; set; } = "08:00";
    public string EndTime { get; set; } = "20:00";
    public bool IsAllDay { get; set; }
    public List<EquipmentBookingItem> Equipment { get; set; } = new();
}

public class EquipmentBookingItem
{
    public int EquipmentId { get; set; }
    public int Quantity { get; set; } = 1;
}

public class BookingResponse
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public int DeskId { get; set; }
    public int DeskNumber { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public DateTime BookingDate { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public bool IsAllDay { get; set; }
    public string Status { get; set; } = "Active";
    public string? CancellationReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<EquipmentItemResponse> Equipment { get; set; } = new();
}

public class EquipmentItemResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public class AdminBookingRequest
{
    public int UserId { get; set; }
    public int DeskId { get; set; }
    public DateTime BookingDate { get; set; }
    public string StartTime { get; set; } = "08:00";
    public string EndTime { get; set; } = "20:00";
    public bool IsAllDay { get; set; }
    public List<EquipmentBookingItem> Equipment { get; set; } = new();
}

public class UserRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
