using Dapper;
using HotDesk.Server.Data;
using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public class EquipmentRepository : IEquipmentRepository
{
    private readonly DapperContext _context;

    public EquipmentRepository(DapperContext context)
    {
        _context = context;
    }

    public IEnumerable<EquipmentResponse> GetByBuilding(int buildingId)
    {
        using var connection = _context.CreateConnection();
        
        var query = @"
            SELECT e.Id, e.BuildingId, e.Name, e.Type, e.TotalQuantity, e.IsActive,
                   b.Name as BuildingName,
                   e.TotalQuantity - COALESCE(
                        (SELECT SUM(be.Quantity) FROM BookingEquipment be
                         JOIN Bookings bk ON be.BookingId = bk.Id
                         WHERE be.EquipmentId = e.Id AND bk.BookingDate >= date('now') 
                         AND bk.Status = 'Active'), 0
                   ) as AvailableQuantity
            FROM Equipment e
            JOIN Buildings b ON e.BuildingId = b.Id
            WHERE e.BuildingId = @BuildingId AND e.IsActive = 1
            ORDER BY e.Type, e.Name";
            
        return connection.Query<EquipmentResponse>(query, new { BuildingId = buildingId });
    }

    public IEnumerable<EquipmentResponse> GetAll()
    {
        using var connection = _context.CreateConnection();
        
        var query = @"
            SELECT e.Id, e.BuildingId, e.Name, e.Type, e.TotalQuantity, e.IsActive,
                   b.Name as BuildingName,
                   e.TotalQuantity - COALESCE(
                        (SELECT SUM(be.Quantity) FROM BookingEquipment be
                         JOIN Bookings bk ON be.BookingId = bk.Id
                         WHERE be.EquipmentId = e.Id AND bk.BookingDate >= date('now') 
                         AND bk.Status = 'Active'), 0
                   ) as AvailableQuantity
            FROM Equipment e
            JOIN Buildings b ON e.BuildingId = b.Id
            WHERE e.IsActive = 1
            ORDER BY b.Name, e.Type, e.Name";
            
        return connection.Query<EquipmentResponse>(query);
    }

    public Equipment? GetById(int id)
    {
        using var connection = _context.CreateConnection();
        var query = "SELECT * FROM Equipment WHERE Id = @Id";
        return connection.QueryFirstOrDefault<Equipment>(query, new { Id = id });
    }

    public Equipment Create(EquipmentRequest request)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            INSERT INTO Equipment (BuildingId, Name, Type, TotalQuantity)
            VALUES (@BuildingId, @Name, @Type, @TotalQuantity);
            SELECT last_insert_rowid();
        ";
        
        var id = connection.ExecuteScalar<int>(query, new
        {
            request.BuildingId,
            request.Name,
            request.Type,
            request.TotalQuantity
        });

        return new Equipment { Id = id, BuildingId = request.BuildingId, Name = request.Name, Type = request.Type };
    }

    public bool Update(int id, EquipmentRequest request)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            UPDATE Equipment SET 
                Name = @Name, 
                Type = @Type, 
                TotalQuantity = @TotalQuantity
            WHERE Id = @Id
        ";
        
        var affected = connection.Execute(query, new
        {
            Id = id,
            request.Name,
            request.Type,
            request.TotalQuantity
        });

        return affected > 0;
    }

    public bool Delete(int id)
    {
        using var connection = _context.CreateConnection();
        var query = "UPDATE Equipment SET IsActive = 0 WHERE Id = @Id";
        var affected = connection.Execute(query, new { Id = id });
        return affected > 0;
    }

    public int GetAvailableQuantity(int equipmentId, DateTime date, string startTime, string endTime)
    {
        using var connection = _context.CreateConnection();
        
        var query = @"
            SELECT e.TotalQuantity - COALESCE(
                (SELECT SUM(be.Quantity) FROM BookingEquipment be
                JOIN Bookings bk ON be.BookingId = bk.Id
                WHERE be.EquipmentId = @EquipmentId 
                AND bk.BookingDate = @Date 
                AND bk.Status = 'Active'
                AND (bk.StartTime < @EndTime AND bk.EndTime > @StartTime)), 0
            ) as Available
            FROM Equipment e
            WHERE e.Id = @EquipmentId";
            
        return connection.ExecuteScalar<int>(query, new 
        { 
            EquipmentId = equipmentId, 
            Date = date.ToString("yyyy-MM-dd"),
            StartTime = startTime,
            EndTime = endTime
        });
    }
}
