using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public interface IBookingRepository
{
    IEnumerable<BookingResponse> GetUserBookings(int userId);
    IEnumerable<BookingResponse> GetAllBookings(DateTime? date = null, int? buildingId = null);
    bool HasOverlappingBooking(int userId, DateTime date, string startTime, string endTime, int? excludeBookingId = null);
    Booking? GetActiveBooking(int deskId, DateTime date, string startTime, string endTime);
    Booking? GetById(int id);
    Booking Create(int userId, BookingRequest request);
    bool Cancel(int bookingId, int userId, string? reason = null);
    bool CancelByAdmin(int bookingId, string? reason = null);
    bool CancelForUser(int bookingId, int userId, string? reason = null);
    int CancelAllForUser(int userId, string? reason = null);
}
