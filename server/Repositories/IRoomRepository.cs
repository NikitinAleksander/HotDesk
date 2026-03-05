using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public interface IRoomRepository
{
    IEnumerable<RoomResponse> GetByBuilding(int buildingId);
    Room? GetById(int id);
    Room Create(RoomRequest request);
    bool Update(int id, RoomRequest request);
    bool Delete(int id);
}
