namespace HotDesk.Server.DTOs;

public class UserResponse
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsBlocked { get; set; }
    public string Status { get; set; } = "Pending";
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<int> AdminBuildingIds { get; set; } = new();
}

public class VerifyUserRequest
{
    public bool Approve { get; set; }
    public string? RejectionReason { get; set; }
}

public class AssignAdminRequest
{
    public int UserId { get; set; }
    public List<int> BuildingIds { get; set; } = new();
}
