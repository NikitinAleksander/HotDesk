using Dapper;
using HotDesk.Server.Data;
using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public class UserRepository : IUserRepository
{
    private readonly DapperContext _context;

    public UserRepository(DapperContext context)
    {
        _context = context;
    }

    public User? GetByUsername(string username)
    {
        using var connection = _context.CreateConnection();
        var query = "SELECT Id, Username, PasswordHash, Role, FullName, Email, IsBlocked, Status, RejectionReason, CreatedAt FROM Users WHERE Username = @Username";
        return connection.QueryFirstOrDefault<User>(query, new { Username = username });
    }

    public User? GetById(int id)
    {
        using var connection = _context.CreateConnection();
        var query = "SELECT Id, Username, PasswordHash, Role, FullName, Email, IsBlocked, Status, RejectionReason, CreatedAt FROM Users WHERE Id = @Id";
        return connection.QueryFirstOrDefault<User>(query, new { Id = id });
    }

    public IEnumerable<UserResponse> GetAll()
    {
        using var connection = _context.CreateConnection();
        var query = "SELECT Id, Username, Role, FullName, Email, IsBlocked, Status, RejectionReason, CreatedAt FROM Users ORDER BY CreatedAt DESC";
        return connection.Query<UserResponse>(query);
    }

    public IEnumerable<UserResponse> GetPendingUsers()
    {
        using var connection = _context.CreateConnection();
        var query = "SELECT Id, Username, Role, FullName, Email, IsBlocked, Status, RejectionReason, CreatedAt FROM Users WHERE Status = 'Pending' ORDER BY CreatedAt DESC";
        return connection.Query<UserResponse>(query);
    }

    public User Create(RegisterRequest request)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            INSERT INTO Users (Username, PasswordHash, Role, FullName, Email, IsBlocked, Status, CreatedAt)
            VALUES (@Username, @PasswordHash, 'User', @FullName, @Email, 0, 'Pending', @CreatedAt);
            SELECT last_insert_rowid();
        ";
        
        var id = connection.ExecuteScalar<int>(query, new
        {
            request.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            request.FullName,
            request.Email,
            CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        });

        return new User
        {
            Id = id,
            Username = request.Username,
            FullName = request.FullName,
            Email = request.Email,
            Role = "User",
            IsBlocked = false,
            Status = RegistrationStatus.Pending
        };
    }

    public bool ApproveUser(int id)
    {
        using var connection = _context.CreateConnection();
        var query = "UPDATE Users SET Status = 'Approved' WHERE Id = @Id";
        var affected = connection.Execute(query, new { Id = id });
        return affected > 0;
    }

    public bool RejectUser(int id, string reason)
    {
        using var connection = _context.CreateConnection();
        var query = "UPDATE Users SET Status = 'Rejected', RejectionReason = @Reason WHERE Id = @Id";
        var affected = connection.Execute(query, new { Id = id, Reason = reason });
        return affected > 0;
    }

    public bool Update(int id, UpdateUserRequest request)
    {
        using var connection = _context.CreateConnection();
        
        var updates = new List<string>();
        if (!string.IsNullOrEmpty(request.FullName)) updates.Add("FullName = @FullName");
        if (!string.IsNullOrEmpty(request.Email)) updates.Add("Email = @Email");
        if (!string.IsNullOrEmpty(request.Role)) updates.Add("Role = @Role");
        if (request.IsBlocked.HasValue) updates.Add("IsBlocked = @IsBlocked");

        if (updates.Count == 0) return false;

        var query = $"UPDATE Users SET {string.Join(", ", updates)} WHERE Id = @Id";
        var affected = connection.Execute(query, new
        {
            Id = id,
            request.FullName,
            request.Email,
            request.Role,
            IsBlocked = request.IsBlocked.HasValue ? (request.IsBlocked.Value ? 1 : 0) : 0
        });

        return affected > 0;
    }

    public bool Delete(int id)
    {
        using var connection = _context.CreateConnection();
        
        connection.Execute("DELETE FROM Bookings WHERE UserId = @Id", new { Id = id });
        var query = "DELETE FROM Users WHERE Id = @Id";
        var affected = connection.Execute(query, new { Id = id });
        return affected > 0;
    }
}
