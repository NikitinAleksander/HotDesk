using System.Security.Claims;
using HotDesk.Server.DTOs;
using HotDesk.Server.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotDesk.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _userRepository;
    private readonly IBookingRepository _bookingRepository;

    public UsersController(IUserRepository userRepository, IBookingRepository bookingRepository)
    {
        _userRepository = userRepository;
        _bookingRepository = bookingRepository;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult GetAll()
    {
        var users = _userRepository.GetAll();
        return Ok(users);
    }

    [HttpGet("pending")]
    [Authorize(Roles = "Admin")]
    public IActionResult GetPending()
    {
        var users = _userRepository.GetPendingUsers();
        return Ok(users);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult GetById(int id)
    {
        var user = _userRepository.GetById(id);
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });
        
        return Ok(new UserResponse
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            IsBlocked = user.IsBlocked,
            CreatedAt = user.CreatedAt
        });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Update(int id, [FromBody] UpdateUserRequest request)
    {
        var result = _userRepository.Update(id, request);
        if (!result)
            return NotFound(new { message = "Пользователь не найден" });
        
        return Ok(new { message = "Пользователь обновлен" });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        
        if (currentUserId == id)
        {
            return BadRequest(new { message = "Нельзя удалить свой собственный аккаунт" });
        }
        
        var result = _userRepository.Delete(id);
        if (!result)
            return NotFound(new { message = "Пользователь не найден" });
        
        return NoContent();
    }

    [HttpPost("{id}/block")]
    [Authorize(Roles = "Admin")]
    public IActionResult Block(int id)
    {
        var result = _userRepository.Update(id, new UpdateUserRequest { IsBlocked = true });
        if (!result)
            return NotFound(new { message = "Пользователь не найден" });
        
        var cancelledBookings = _bookingRepository.CancelAllForUser(id, "Пользователь заблокирован");
        
        return Ok(new { message = $"Пользователь заблокирован. Отменено бронирований: {cancelledBookings}" });
    }

    [HttpPost("{id}/unblock")]
    [Authorize(Roles = "Admin")]
    public IActionResult Unblock(int id)
    {
        var result = _userRepository.Update(id, new UpdateUserRequest { IsBlocked = false });
        if (!result)
            return NotFound(new { message = "Пользователь не найден" });
        
        return Ok(new { message = "Пользователь разблокирован" });
    }

    [HttpPost("{id}/promote")]
    [Authorize(Roles = "Admin")]
    public IActionResult PromoteToAdmin(int id)
    {
        var result = _userRepository.Update(id, new UpdateUserRequest { Role = "Admin" });
        if (!result)
            return NotFound(new { message = "Пользователь не найден" });
        
        return Ok(new { message = "Пользователь назначен администратором" });
    }

    [HttpPost("{id}/demote")]
    [Authorize(Roles = "Admin")]
    public IActionResult DemoteToUser(int id)
    {
        var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        
        if (currentUserId == id)
        {
            return BadRequest(new { message = "Нельзя понизить свой собственный аккаунт" });
        }
        
        var result = _userRepository.Update(id, new UpdateUserRequest { Role = "User" });
        if (!result)
            return NotFound(new { message = "Пользователь не найден" });
        
        return Ok(new { message = "Пользователь понижен до обычного пользователя" });
    }

    [HttpPost("{id}/approve")]
    [Authorize(Roles = "Admin")]
    public IActionResult ApproveUser(int id)
    {
        var result = _userRepository.ApproveUser(id);
        if (!result)
            return NotFound(new { message = "Пользователь не найден" });
        
        return Ok(new { message = "Пользователь подтверждён" });
    }

    [HttpPost("{id}/reject")]
    [Authorize(Roles = "Admin")]
    public IActionResult RejectUser(int id, [FromBody] RejectUserRequest request)
    {
        if (string.IsNullOrEmpty(request.Reason))
        {
            return BadRequest(new { message = "Причина отказа обязательна" });
        }
        
        var result = _userRepository.RejectUser(id, request.Reason);
        if (!result)
            return NotFound(new { message = "Пользователь не найден" });
        
        return Ok(new { message = "Пользователь отклонён" });
    }
}

public class RejectUserRequest
{
    public string Reason { get; set; } = string.Empty;
}
