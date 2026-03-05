using HotDesk.Server.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotDesk.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class BookingsAdminController : ControllerBase
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IUserRepository _userRepository;

    public BookingsAdminController(IBookingRepository bookingRepository, IUserRepository userRepository)
    {
        _bookingRepository = bookingRepository;
        _userRepository = userRepository;
    }

    [HttpGet]
    public IActionResult GetAllBookings([FromQuery] DateTime? date = null, [FromQuery] int? buildingId = null)
    {
        var bookings = _bookingRepository.GetAllBookings(date, buildingId);
        return Ok(bookings);
    }

    [HttpGet("user/{userId}")]
    public IActionResult GetUserBookings(int userId)
    {
        var user = _userRepository.GetById(userId);
        if (user == null)
            return NotFound(new { message = "User not found" });

        var bookings = _bookingRepository.GetUserBookings(userId);
        return Ok(bookings);
    }

    [HttpPut("{id}/cancel")]
    public IActionResult Cancel(int id, [FromBody] CancelBookingRequest request)
    {
        var result = _bookingRepository.CancelByAdmin(id, request?.Reason);
        if (!result)
            return NotFound(new { message = "Booking not found" });

        return Ok(new { message = "Booking cancelled" });
    }

    [HttpPut("{id}/approve-cancel")]
    public IActionResult ApproveCancellation(int id)
    {
        var result = _bookingRepository.CancelByAdmin(id, null);
        if (!result)
            return NotFound(new { message = "Booking not found" });

        return Ok(new { message = "Booking cancelled" });
    }

    [HttpPut("{id}/reject-cancel")]
    public IActionResult RejectCancellation(int id)
    {
        var booking = _bookingRepository.GetById(id);
        if (booking == null)
            return NotFound(new { message = "Booking not found" });

        var result = _bookingRepository.Cancel(booking.Id, booking.UserId, null);
        if (!result)
            return NotFound(new { message = "Booking not found" });

        return Ok(new { message = "Booking restored" });
    }
}
