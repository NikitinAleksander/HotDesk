using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public interface IEquipmentRepository
{
    IEnumerable<EquipmentResponse> GetByBuilding(int buildingId);
    IEnumerable<EquipmentResponse> GetAll();
    Equipment? GetById(int id);
    Equipment Create(EquipmentRequest request);
    bool Update(int id, EquipmentRequest request);
    bool Delete(int id);
    int GetAvailableQuantity(int equipmentId, DateTime date, string startTime, string endTime);
}
