using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public interface IDeskRepository
{
    IEnumerable<DeskResponse> GetAll(DeskFilterRequest? filter = null);
    Desk? GetById(int id);
    Desk Create(Desk desk);
    bool Update(int id, Desk desk);
    bool Delete(int id);
}
