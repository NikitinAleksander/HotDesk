using System.Security.Claims;
using HotDesk.Server.DTOs;
using HotDesk.Server.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotDesk.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoomsController : ControllerBase
{
    private readonly IRoomRepository _roomRepository;
    private readonly IDeskRepository _deskRepository;

    public RoomsController(IRoomRepository roomRepository, IDeskRepository deskRepository)
    {
        _roomRepository = roomRepository;
        _deskRepository = deskRepository;
    }

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var rooms = _roomRepository.GetByBuilding(id);
        return Ok(rooms);
    }

    [HttpGet("room/{id}")]
    public IActionResult GetRoom(int id)
    {
        var room = _roomRepository.GetById(id);
        if (room == null)
            return NotFound(new { message = "Room not found" });
        
        return Ok(room);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult Create([FromBody] RoomRequest request)
    {
        var room = _roomRepository.Create(request);
        return CreatedAtAction(nameof(GetRoom), new { id = room.Id }, room);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Update(int id, [FromBody] RoomRequest request)
    {
        var result = _roomRepository.Update(id, request);
        if (!result)
            return NotFound(new { message = "Room not found" });
        
        return Ok(new { message = "Room updated" });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        var result = _roomRepository.Delete(id);
        if (!result)
            return NotFound(new { message = "Room not found" });
        
        return NoContent();
    }
}
