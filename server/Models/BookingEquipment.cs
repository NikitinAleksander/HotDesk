namespace HotDesk.Server.Models;

public class BookingEquipment
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public int EquipmentId { get; set; }
    public int Quantity { get; set; } = 1;
}
