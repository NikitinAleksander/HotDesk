namespace HotDesk.Server.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsBlocked { get; set; } = false;
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Pending;
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public enum RegistrationStatus
{
    Pending,    // Ожидает подтверждения администратора
    Approved,   // Подтверждён
    Rejected    // Отклонён
}
