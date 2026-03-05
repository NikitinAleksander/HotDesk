using System.Security.Claims;
using HotDesk.Server.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotDesk.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingRepository _bookingRepository;

    public BookingsController(IBookingRepository bookingRepository)
    {
        _bookingRepository = bookingRepository;
    }

    [HttpGet]
    public IActionResult GetMyBookings()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        var bookings = _bookingRepository.GetUserBookings(userId);
        return Ok(bookings);
    }

    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public IActionResult GetAllBookings([FromQuery] DateTime? date = null, [FromQuery] int? buildingId = null)
    {
        var bookings = _bookingRepository.GetAllBookings(date, buildingId);
        return Ok(bookings);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "User,Admin")]
    public IActionResult Cancel(int id, [FromBody] CancelBookingRequest? request = null)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        var role = User.FindFirst(ClaimTypes.Role)?.Value;

        if (role == "Admin")
        {
            var result = _bookingRepository.CancelByAdmin(id, request?.Reason);
            if (!result)
                return NotFound(new { message = "Бронирование не найдено" });
            return Ok(new { message = "Бронирование отменено" });
        }
        else
        {
            var result = _bookingRepository.Cancel(id, userId, request?.Reason);
            if (!result)
                return NotFound(new { message = "Бронирование не найдено" });
            return Ok(new { message = "Бронирование отменено" });
        }
    }
}
