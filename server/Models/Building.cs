namespace HotDesk.Server.Models;

public class Building
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;
    public TimeSpan WorkStart { get; set; } = new TimeSpan(8, 0, 0);
    public TimeSpan WorkEnd { get; set; } = new TimeSpan(20, 0, 0);
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
