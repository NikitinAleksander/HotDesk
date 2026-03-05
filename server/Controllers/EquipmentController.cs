using System.Security.Claims;
using HotDesk.Server.DTOs;
using HotDesk.Server.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotDesk.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EquipmentController : ControllerBase
{
    private readonly IEquipmentRepository _equipmentRepository;

    public EquipmentController(IEquipmentRepository equipmentRepository)
    {
        _equipmentRepository = equipmentRepository;
    }

    [HttpGet("{id}")]
    public IActionResult GetByBuilding(int id)
    {
        var equipment = _equipmentRepository.GetByBuilding(id);
        return Ok(equipment);
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult GetAll()
    {
        var equipment = _equipmentRepository.GetAll();
        return Ok(equipment);
    }

    [HttpGet("item/{id}")]
    public IActionResult GetById(int id)
    {
        var equipment = _equipmentRepository.GetById(id);
        if (equipment == null)
            return NotFound(new { message = "Equipment not found" });
        
        return Ok(equipment);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult Create([FromBody] EquipmentRequest request)
    {
        if (request.TotalQuantity < 1)
            return BadRequest(new { message = "Количество оборудования должно быть не менее 1" });

        var equipment = _equipmentRepository.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = equipment.Id }, equipment);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Update(int id, [FromBody] EquipmentRequest request)
    {
        if (request.TotalQuantity < 1)
            return BadRequest(new { message = "Количество оборудования должно быть не менее 1" });

        var result = _equipmentRepository.Update(id, request);
        if (!result)
            return NotFound(new { message = "Оборудование не найдено" });
        
        return Ok(new { message = "Оборудование обновлено" });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        var result = _equipmentRepository.Delete(id);
        if (!result)
            return NotFound(new { message = "Equipment not found" });
        
        return NoContent();
    }
}
