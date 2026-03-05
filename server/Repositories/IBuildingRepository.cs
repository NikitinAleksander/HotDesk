using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public interface IBuildingRepository
{
    IEnumerable<BuildingResponse> GetAll();
    Building? GetById(int id);
    Building Create(BuildingRequest request);
    bool Update(int id, BuildingRequest request);
    bool Delete(int id);
}
