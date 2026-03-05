namespace HotDesk.Server.DTOs;

public class UpdateUserRequest
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Role { get; set; }
    public bool? IsBlocked { get; set; }
}
