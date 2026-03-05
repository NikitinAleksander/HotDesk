using System.Security.Claims;
using HotDesk.Server.DTOs;
using HotDesk.Server.Models;
using HotDesk.Server.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotDesk.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DesksController : ControllerBase
{
    private readonly IDeskRepository _deskRepository;
    private readonly IBookingRepository _bookingRepository;
    private readonly IEquipmentRepository _equipmentRepository;

    public DesksController(
        IDeskRepository deskRepository, 
        IBookingRepository bookingRepository,
        IEquipmentRepository equipmentRepository)
    {
        _deskRepository = deskRepository;
        _bookingRepository = bookingRepository;
        _equipmentRepository = equipmentRepository;
    }

    [HttpGet]
    public IActionResult GetAll(
        [FromQuery] DateTime? date = null,
        [FromQuery] int? roomId = null,
        [FromQuery] bool? hasMonitor = null, 
        [FromQuery] string? monitorSize = null, 
        [FromQuery] int? monitorCount = null, 
        [FromQuery] bool? hasHeadphones = null, 
        [FromQuery] bool? hasStandingDesk = null)
    {
        var filter = new DeskFilterRequest
        {
            Date = date,
            RoomId = roomId,
            HasMonitor = hasMonitor,
            MonitorSize = monitorSize,
            MonitorCount = monitorCount,
            HasHeadphones = hasHeadphones,
            HasStandingDesk = hasStandingDesk
        };
        var desks = _deskRepository.GetAll(filter);
        return Ok(desks);
    }

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var desk = _deskRepository.GetById(id);
        if (desk == null)
            return NotFound(new { message = "Desk not found" });
        
        return Ok(desk);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult Create([FromBody] DeskRequest request)
    {
        if (request.Number < 1)
            return BadRequest(new { message = "Номер стола должен быть положительным числом" });

        var desk = new Desk
        {
            RoomId = request.RoomId,
            Number = request.Number,
            HasMonitor = request.HasMonitor,
            MonitorSize = request.MonitorSize,
            MonitorCount = request.MonitorCount,
            HasHeadphones = request.HasHeadphones,
            HasStandingDesk = request.HasStandingDesk,
            Notes = request.Notes
        };
        
        var createdDesk = _deskRepository.Create(desk);
        return CreatedAtAction(nameof(GetById), new { id = createdDesk.Id }, createdDesk);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Update(int id, [FromBody] DeskRequest request)
    {
        var desk = new Desk
        {
            RoomId = request.RoomId,
            Number = request.Number,
            HasMonitor = request.HasMonitor,
            MonitorSize = request.MonitorSize,
            MonitorCount = request.MonitorCount,
            HasHeadphones = request.HasHeadphones,
            HasStandingDesk = request.HasStandingDesk,
            Notes = request.Notes
        };
        
        var result = _deskRepository.Update(id, desk);
        if (!result)
            return NotFound(new { message = "Desk not found" });
        
        return Ok(new { message = "Desk updated" });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        var result = _deskRepository.Delete(id);
        if (!result)
            return NotFound(new { message = "Desk not found" });
        
        return NoContent();
    }

    [HttpPost("{id}/book")]
    [Authorize(Roles = "User,Admin")]
    public IActionResult Book(int id, [FromBody] BookingRequest request)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        
        var now = DateTime.UtcNow;
        var localNow = now.ToLocalTime();
        var bookingDate = request.BookingDate.Date;
        var today = localNow.Date;
        
        if (request.IsAllDay && bookingDate == today)
        {
            return BadRequest(new { message = "Нельзя бронировать на весь день на сегодняшний день. Выберите конкретное время." });
        }
        
        var startTime = request.IsAllDay ? "08:00" : request.StartTime;
        var endTime = request.IsAllDay ? "20:00" : request.EndTime;
        
        if (!ValidateTimeSlot(startTime, endTime))
        {
            return BadRequest(new { message = "Время должно быть кратно 30 минутам" });
        }

        if (bookingDate < today)
        {
            return BadRequest(new { message = "Нельзя бронировать на прошедшую дату" });
        }
        
        if (bookingDate == today)
        {
            var currentTime = new TimeSpan(localNow.Hour, localNow.Minute, 0);
            var minStartTime = currentTime.Add(TimeSpan.FromMinutes(30));
            
            var minutes = minStartTime.Minutes;
            var hours = minStartTime.Hours;
            
            if (minutes > 0 && minutes <= 30)
            {
                minStartTime = TimeSpan.FromHours(hours) + TimeSpan.FromMinutes(30);
            }
            else if (minutes > 30)
            {
                minStartTime = TimeSpan.FromHours(hours + 1);
            }
            
            var requestedStart = TimeSpan.Parse(startTime);
            if (requestedStart < minStartTime)
            {
                return BadRequest(new { message = $"Минимальное время бронирования - {minStartTime:hh\\:mm} (минимум 30 минут от текущего времени)" });
            }
        }

        if (_bookingRepository.HasOverlappingBooking(userId, request.BookingDate, startTime, endTime))
        {
            return BadRequest(new { message = "У вас уже есть бронирование на это время" });
        }

        var existingBooking = _bookingRepository.GetActiveBooking(id, request.BookingDate, startTime, endTime);
        if (existingBooking != null)
        {
            return BadRequest(new { message = "Этот стол уже забронирован на выбранное время" });
        }

        if (request.Equipment != null)
        {
            foreach (var eq in request.Equipment)
            {
                var available = _equipmentRepository.GetAvailableQuantity(eq.EquipmentId, request.BookingDate, startTime, endTime);
                if (available < eq.Quantity)
                {
                    return BadRequest(new { message = $"Недостаточно оборудования. Доступно только {available} шт." });
                }
            }
        }

        request.DeskId = id;
        request.StartTime = startTime;
        request.EndTime = endTime;
        
        var booking = _bookingRepository.Create(userId, request);
        
        return Ok(new { message = "Desk booked successfully", bookingId = booking.Id });
    }

    [HttpPost("admin/book")]
    [Authorize(Roles = "Admin")]
    public IActionResult AdminBook([FromBody] AdminBookingRequest request)
    {
        if (!request.IsAllDay)
        {
            if (string.IsNullOrEmpty(request.StartTime) || string.IsNullOrEmpty(request.EndTime))
                return BadRequest(new { message = "Укажите время начала и окончания" });

            if (!ValidateTimeSlot(request.StartTime, request.EndTime))
                return BadRequest(new { message = "Время должно быть кратно 30 минутам (например: 09:00, 09:30, 10:00)" });
        }

        var startTime = request.IsAllDay ? "08:00" : request.StartTime;
        var endTime = request.IsAllDay ? "20:00" : request.EndTime;

        var existingBooking = _bookingRepository.GetActiveBooking(request.DeskId, request.BookingDate, startTime, endTime);
        if (existingBooking != null)
        {
            return BadRequest(new { message = "Этот стол уже забронирован на выбранное время" });
        }

        if (request.Equipment != null && request.Equipment.Count > 0)
        {
            foreach (var eq in request.Equipment)
            {
                var available = _equipmentRepository.GetAvailableQuantity(eq.EquipmentId, request.BookingDate, startTime, endTime);
                if (available < eq.Quantity)
                {
                    return BadRequest(new { message = $"Недостаточно оборудования. Доступно только {available} шт." });
                }
            }
        }

        var bookingRequest = new BookingRequest
        {
            DeskId = request.DeskId,
            BookingDate = request.BookingDate,
            StartTime = startTime,
            EndTime = endTime,
            IsAllDay = request.IsAllDay,
            Equipment = request.Equipment ?? new List<EquipmentBookingItem>()
        };

        var booking = _bookingRepository.Create(request.UserId, bookingRequest);
        
        return Ok(new { message = "Бронирование успешно создано", bookingId = booking.Id });
    }

    [HttpDelete("admin/booking/{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult AdminCancelBooking(int id)
    {
        var result = _bookingRepository.CancelByAdmin(id);
        if (!result)
            return NotFound(new { message = "Booking not found" });
        
        return NoContent();
    }

    private bool ValidateTimeSlot(string start, string end)
    {
        try
        {
            var startParts = start.Split(':');
            var endParts = end.Split(':');
            
            var startMinutes = int.Parse(startParts[0]) * 60 + int.Parse(startParts[1]);
            var endMinutes = int.Parse(endParts[0]) * 60 + int.Parse(endParts[1]);
            
            return startMinutes % 30 == 0 && endMinutes % 30 == 0 && startMinutes < endMinutes;
        }
        catch
        {
            return false;
        }
    }
}
