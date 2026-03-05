using System.Security.Claims;
using HotDesk.Server.DTOs;
using HotDesk.Server.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotDesk.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BuildingsController : ControllerBase
{
    private readonly IBuildingRepository _buildingRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly IDeskRepository _deskRepository;
    private readonly IEquipmentRepository _equipmentRepository;

    public BuildingsController(
        IBuildingRepository buildingRepository,
        IRoomRepository roomRepository,
        IDeskRepository deskRepository,
        IEquipmentRepository equipmentRepository)
    {
        _buildingRepository = buildingRepository;
        _roomRepository = roomRepository;
        _deskRepository = deskRepository;
        _equipmentRepository = equipmentRepository;
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var buildings = _buildingRepository.GetAll();
        return Ok(buildings);
    }

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var building = _buildingRepository.GetById(id);
        if (building == null)
            return NotFound(new { message = "Building not found" });
        
        return Ok(building);
    }

    [HttpGet("{id}/rooms")]
    public IActionResult GetRooms(int id)
    {
        var rooms = _roomRepository.GetByBuilding(id);
        return Ok(rooms);
    }

    [HttpGet("{id}/equipment")]
    public IActionResult GetEquipment(int id)
    {
        var equipment = _equipmentRepository.GetByBuilding(id);
        return Ok(equipment);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult Create([FromBody] BuildingRequest request)
    {
        var building = _buildingRepository.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = building.Id }, building);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Update(int id, [FromBody] BuildingRequest request)
    {
        var result = _buildingRepository.Update(id, request);
        if (!result)
            return NotFound(new { message = "Building not found" });
        
        return Ok(new { message = "Building updated" });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        var result = _buildingRepository.Delete(id);
        if (!result)
            return NotFound(new { message = "Building not found" });
        
        return NoContent();
    }
}
