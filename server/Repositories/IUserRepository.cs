using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public interface IUserRepository
{
    User? GetByUsername(string username);
    User? GetById(int id);
    IEnumerable<UserResponse> GetAll();
    IEnumerable<UserResponse> GetPendingUsers();
    User Create(RegisterRequest request);
    bool ApproveUser(int id);
    bool RejectUser(int id, string reason);
    bool Update(int id, UpdateUserRequest request);
    bool Delete(int id);
}
