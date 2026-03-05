using Dapper;
using HotDesk.Server.Data;
using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public class BuildingRepository : IBuildingRepository
{
    private readonly DapperContext _context;

    public BuildingRepository(DapperContext context)
    {
        _context = context;
    }

    public IEnumerable<BuildingResponse> GetAll()
    {
        using var connection = _context.CreateConnection();
        
        var query = @"
            SELECT b.Id, b.Name, b.Address, b.PhotoUrl, b.WorkStart, b.WorkEnd, b.IsActive,
                   (SELECT COUNT(*) FROM Rooms WHERE BuildingId = b.Id AND IsActive = 1) as RoomsCount,
                   (SELECT COUNT(DISTINCT d.Id) FROM Desks d 
                    JOIN Rooms r ON d.RoomId = r.Id 
                    WHERE r.BuildingId = b.Id AND d.IsActive = 1 
                    AND NOT EXISTS (SELECT 1 FROM Bookings bk 
                    WHERE bk.DeskId = d.Id AND date(bk.BookingDate) = date('now') 
                    AND bk.Status = 'Active')) as AvailableDesksToday
            FROM Buildings b
            WHERE b.IsActive = 1
            ORDER BY b.Name";
            
        return connection.Query<BuildingResponse>(query);
    }

    public Building? GetById(int id)
    {
        using var connection = _context.CreateConnection();
        var query = "SELECT * FROM Buildings WHERE Id = @Id";
        return connection.QueryFirstOrDefault<Building>(query, new { Id = id });
    }

    public Building Create(BuildingRequest request)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            INSERT INTO Buildings (Name, Address, PhotoUrl, WorkStart, WorkEnd)
            VALUES (@Name, @Address, @PhotoUrl, @WorkStart, @WorkEnd);
            SELECT last_insert_rowid();
        ";
        
        var id = connection.ExecuteScalar<int>(query, new
        {
            request.Name,
            request.Address,
            request.PhotoUrl,
            WorkStart = request.WorkStart.ToString(@"hh\:mm"),
            WorkEnd = request.WorkEnd.ToString(@"hh\:mm")
        });

        return new Building { Id = id, Name = request.Name, Address = request.Address };
    }

    public bool Update(int id, BuildingRequest request)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            UPDATE Buildings SET 
                Name = @Name, 
                Address = @Address, 
                PhotoUrl = @PhotoUrl, 
                WorkStart = @WorkStart, 
                WorkEnd = @WorkEnd
            WHERE Id = @Id
        ";
        
        var affected = connection.Execute(query, new
        {
            Id = id,
            request.Name,
            request.Address,
            request.PhotoUrl,
            WorkStart = request.WorkStart.ToString(@"hh\:mm"),
            WorkEnd = request.WorkEnd.ToString(@"hh\:mm")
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
            connection.Execute("DELETE FROM BookingEquipment WHERE BookingId IN (SELECT Id FROM Bookings WHERE DeskId IN (SELECT Id FROM Desks WHERE RoomId IN (SELECT Id FROM Rooms WHERE BuildingId = @Id)))", new { Id = id }, transaction);
            connection.Execute("DELETE FROM Bookings WHERE DeskId IN (SELECT Id FROM Desks WHERE RoomId IN (SELECT Id FROM Rooms WHERE BuildingId = @Id))", new { Id = id }, transaction);
            connection.Execute("DELETE FROM Desks WHERE RoomId IN (SELECT Id FROM Rooms WHERE BuildingId = @Id)", new { Id = id }, transaction);
            connection.Execute("DELETE FROM Rooms WHERE BuildingId = @Id", new { Id = id }, transaction);
            connection.Execute("DELETE FROM Equipment WHERE BuildingId = @Id", new { Id = id }, transaction);
            connection.Execute("DELETE FROM BuildingAdmins WHERE BuildingId = @Id", new { Id = id }, transaction);
            connection.Execute("DELETE FROM Buildings WHERE Id = @Id", new { Id = id }, transaction);
            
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
