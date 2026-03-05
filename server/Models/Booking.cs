namespace HotDesk.Server.Models;

public class Booking
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int DeskId { get; set; }
    public DateTime BookingDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public bool IsAllDay { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? CancellationReason { get; set; }
}

public enum BookingStatus
{
    Active,      // Бронирование подтверждено
    Pending,     // Ожидает подтверждения (отмена или новое бронирование)
    Cancelled,   // Отменено (подтверждено админом)
    Completed    // Завершено
}
