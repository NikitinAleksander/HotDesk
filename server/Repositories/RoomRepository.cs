using Dapper;
using HotDesk.Server.Data;
using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public class RoomRepository : IRoomRepository
{
    private readonly DapperContext _context;

    public RoomRepository(DapperContext context)
    {
        _context = context;
    }

    public IEnumerable<RoomResponse> GetByBuilding(int buildingId)
    {
        using var connection = _context.CreateConnection();
        
        var query = @"
            SELECT r.Id, r.BuildingId, r.Name, r.Description, r.PhotoUrl, r.Capacity, r.IsActive,
                   b.Name as BuildingName,
                   (SELECT COUNT(*) FROM Desks WHERE RoomId = r.Id AND IsActive = 1) as DesksCount,
                   (SELECT COUNT(*) FROM Desks d 
                    WHERE d.RoomId = r.Id AND d.IsActive = 1 
                    AND NOT EXISTS (SELECT 1 FROM Bookings bk 
                    WHERE bk.DeskId = d.Id AND date(bk.BookingDate) = date('now') 
                    AND bk.Status = 'Active')) as AvailableDesksToday
            FROM Rooms r
            JOIN Buildings b ON r.BuildingId = b.Id
            WHERE r.BuildingId = @BuildingId AND r.IsActive = 1
            ORDER BY r.Name";
            
        return connection.Query<RoomResponse>(query, new { BuildingId = buildingId });
    }

    public Room? GetById(int id)
    {
        using var connection = _context.CreateConnection();
        var query = "SELECT * FROM Rooms WHERE Id = @Id";
        return connection.QueryFirstOrDefault<Room>(query, new { Id = id });
    }

    public Room Create(RoomRequest request)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            INSERT INTO Rooms (BuildingId, Name, Description, PhotoUrl)
            VALUES (@BuildingId, @Name, @Description, @PhotoUrl);
            SELECT last_insert_rowid();
        ";
        
        var id = connection.ExecuteScalar<int>(query, new
        {
            request.BuildingId,
            request.Name,
            request.Description,
            request.PhotoUrl
        });

        return new Room { Id = id, BuildingId = request.BuildingId, Name = request.Name };
    }

    public bool Update(int id, RoomRequest request)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            UPDATE Rooms SET 
                Name = @Name, 
                Description = @Description, 
                PhotoUrl = @PhotoUrl
            WHERE Id = @Id
        ";
        
        var affected = connection.Execute(query, new
        {
            Id = id,
            request.Name,
            request.Description,
            request.PhotoUrl
        });

        return affected > 0;
    }

    public bool Delete(int id)
    {
        using var connection = _context.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        
        try
        {
            connection.Execute("DELETE FROM BookingEquipment WHERE BookingId IN (SELECT Id FROM Bookings WHERE DeskId IN (SELECT Id FROM Desks WHERE RoomId = @Id))", new { Id = id }, transaction);
            connection.Execute("DELETE FROM Bookings WHERE DeskId IN (SELECT Id FROM Desks WHERE RoomId = @Id)", new { Id = id }, transaction);
            connection.Execute("DELETE FROM Desks WHERE RoomId = @Id", new { Id = id }, transaction);
            connection.Execute("DELETE FROM Rooms WHERE Id = @Id", new { Id = id }, transaction);
            
            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            return false;
        }
    }
}
