using Dapper;
using HotDesk.Server.Data;
using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly DapperContext _context;

    public BookingRepository(DapperContext context)
    {
        _context = context;
    }

    public IEnumerable<BookingResponse> GetUserBookings(int userId)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            SELECT b.Id, b.UserId, u.Username as UserName, u.FullName as UserFullName,
                   b.DeskId, d.Number as DeskNumber, r.Name as RoomName, bld.Name as BuildingName,
                   b.BookingDate, b.StartTime, b.EndTime, b.IsAllDay, b.Status, b.CancellationReason, b.CreatedAt
            FROM Bookings b
            JOIN Desks d ON b.DeskId = d.Id
            JOIN Rooms r ON d.RoomId = r.Id
            JOIN Buildings bld ON r.BuildingId = bld.Id
            JOIN Users u ON b.UserId = u.Id
            WHERE b.UserId = @UserId
            ORDER BY b.BookingDate DESC, b.StartTime
        ";
        return connection.Query<BookingResponse>(query, new { UserId = userId });
    }

    public IEnumerable<BookingResponse> GetAllBookings(DateTime? date = null, int? buildingId = null)
    {
        using var connection = _context.CreateConnection();

        var sql = @"
            SELECT b.Id, b.UserId, u.Username as UserName, u.FullName as UserFullName,
                   b.DeskId, d.Number as DeskNumber, r.Name as RoomName, bld.Name as BuildingName,
                   b.BookingDate, b.StartTime, b.EndTime, b.IsAllDay, b.Status, b.CancellationReason, b.CreatedAt
            FROM Bookings b
            JOIN Users u ON b.UserId = u.Id
            JOIN Desks d ON b.DeskId = d.Id
            JOIN Rooms r ON d.RoomId = r.Id
            JOIN Buildings bld ON r.BuildingId = bld.Id
            WHERE 1=1";

        if (date.HasValue)
            sql += " AND b.BookingDate = @Date";
        if (buildingId.HasValue)
            sql += " AND bld.Id = @BuildingId";

        sql += " ORDER BY b.BookingDate DESC, b.StartTime";

        var bookings = connection.Query<BookingResponse>(sql, new {
            Date = date?.ToString("yyyy-MM-dd"),
            BuildingId = buildingId
        });

        foreach (var booking in bookings)
        {
            var eqQuery = @"
                SELECT be.EquipmentId as Id, e.Name, be.Quantity
                FROM BookingEquipment be
                JOIN Equipment e ON be.EquipmentId = e.Id
                WHERE be.BookingId = @BookingId";
            booking.Equipment = connection.Query<EquipmentItemResponse>(eqQuery, new { BookingId = booking.Id }).ToList();
        }

        return bookings;
    }

    public bool HasOverlappingBooking(int userId, DateTime date, string startTime, string endTime, int? excludeBookingId = null)
    {
        using var connection = _context.CreateConnection();

        var query = @"
            SELECT COUNT(*) FROM Bookings
            WHERE UserId = @UserId
            AND BookingDate = @Date
            AND Status = 'Active'
            AND (StartTime < @EndTime AND EndTime > @StartTime)";

        if (excludeBookingId.HasValue)
        {
            query += " AND Id != @ExcludeId";
        }

        var count = connection.ExecuteScalar<int>(query, new
        {
            UserId = userId,
            Date = date.ToString("yyyy-MM-dd"),
            StartTime = startTime,
            EndTime = endTime,
            ExcludeId = excludeBookingId
        });

        return count > 0;
    }

    public Booking? GetActiveBooking(int deskId, DateTime date, string startTime, string endTime)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            SELECT Id, UserId, DeskId, BookingDate, StartTime, EndTime, IsAllDay, Status, CreatedAt
            FROM Bookings
            WHERE DeskId = @DeskId AND BookingDate = @Date AND Status = 'Active'
            AND (StartTime < @EndTime AND EndTime > @StartTime)
        ";
        return connection.QueryFirstOrDefault<Booking>(query, new
        {
            DeskId = deskId,
            Date = date.ToString("yyyy-MM-dd"),
            StartTime = startTime,
            EndTime = endTime
        });
    }

    public Booking? GetById(int id)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            SELECT Id, UserId, DeskId, BookingDate, StartTime, EndTime, IsAllDay, Status, CreatedAt
            FROM Bookings WHERE Id = @Id";
        return connection.QueryFirstOrDefault<Booking>(query, new { Id = id });
    }

    public Booking Create(int userId, BookingRequest request)
    {
        using var connection = _context.CreateConnection();

        connection.Open();

        try
        {
            var startTime = string.IsNullOrEmpty(request.StartTime) ? "08:00" : request.StartTime;
            var endTime = string.IsNullOrEmpty(request.EndTime) ? "20:00" : request.EndTime;

            var bookingQuery = @"
                INSERT INTO Bookings (UserId, DeskId, BookingDate, StartTime, EndTime, IsAllDay, Status, CreatedAt)
                VALUES (@UserId, @DeskId, @BookingDate, @StartTime, @EndTime, @IsAllDay, 'Active', @CreatedAt);
                SELECT last_insert_rowid();
            ";

            var id = connection.ExecuteScalar<int>(bookingQuery, new
            {
                UserId = userId,
                request.DeskId,
                BookingDate = request.BookingDate.ToString("yyyy-MM-dd"),
                StartTime = startTime,
                EndTime = endTime,
                IsAllDay = request.IsAllDay ? 1 : 0,
                CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            });

            if (request.Equipment != null && request.Equipment.Count > 0)
            {
                foreach (var eq in request.Equipment)
                {
                    var eqQuery = @"
                        INSERT INTO BookingEquipment (BookingId, EquipmentId, Quantity)
                        VALUES (@BookingId, @EquipmentId, @Quantity)
                    ";
                    connection.Execute(eqQuery, new
                    {
                        BookingId = id,
                        eq.EquipmentId,
                        eq.Quantity
                    });
                }
            }

            return new Booking
            {
                Id = id,
                UserId = userId,
                DeskId = request.DeskId,
                BookingDate = request.BookingDate,
                StartTime = TimeSpan.Parse(startTime),
                EndTime = TimeSpan.Parse(endTime),
                IsAllDay = request.IsAllDay,
                Status = BookingStatus.Active,
                CreatedAt = DateTime.Now
            };
        }
        catch (Exception ex)
        {
            throw new Exception("Failed to create booking: " + ex.Message, ex);
        }
    }

    public bool Cancel(int bookingId, int userId, string? reason = null)
    {
        using var connection = _context.CreateConnection();
        var query = "UPDATE Bookings SET Status = 'Cancelled', CancellationReason = @Reason WHERE Id = @Id AND UserId = @UserId AND Status = 'Active'";
        var affected = connection.Execute(query, new { Id = bookingId, UserId = userId, Reason = reason });
        return affected > 0;
    }

    public bool CancelByAdmin(int bookingId, string? reason = null)
    {
        using var connection = _context.CreateConnection();
        var query = "UPDATE Bookings SET Status = 'Cancelled', CancellationReason = @Reason WHERE Id = @Id AND Status = 'Active'";
        var affected = connection.Execute(query, new { Id = bookingId, Reason = reason });
        return affected > 0;
    }

    public bool CancelForUser(int bookingId, int userId, string? reason = null)
    {
        using var connection = _context.CreateConnection();
        var query = "UPDATE Bookings SET Status = 'Cancelled', CancellationReason = @Reason WHERE Id = @Id AND UserId = @UserId AND Status = 'Active'";
        var affected = connection.Execute(query, new { Id = bookingId, UserId = userId, Reason = reason });
        return affected > 0;
    }

    public int CancelAllForUser(int userId, string? reason = null)
    {
        using var connection = _context.CreateConnection();
        var query = "UPDATE Bookings SET Status = 'Cancelled', CancellationReason = @Reason WHERE UserId = @UserId AND Status = 'Active'";
        var affected = connection.Execute(query, new { UserId = userId, Reason = reason });
        return affected;
    }

    public IEnumerable<BookingResponse> GetPendingCancellations(int? buildingId = null)
    {
        using var connection = _context.CreateConnection();

        var sql = @"
            SELECT b.Id, b.UserId, u.Username as UserName, u.FullName as UserFullName,
                   b.DeskId, d.Number as DeskNumber, r.Name as RoomName, bld.Name as BuildingName,
                   b.BookingDate, b.StartTime, b.EndTime, b.IsAllDay, b.Status, b.CancellationReason, b.CreatedAt
            FROM Bookings b
            JOIN Users u ON b.UserId = u.Id
            JOIN Desks d ON b.DeskId = d.Id
            JOIN Rooms r ON d.RoomId = r.Id
            JOIN Buildings bld ON r.BuildingId = bld.Id
            WHERE b.Status = 'Pending'";

        if (buildingId.HasValue)
            sql += " AND bld.Id = @BuildingId";

        sql += " ORDER BY b.BookingDate DESC";

        var bookings = connection.Query<BookingResponse>(sql, new { BuildingId = buildingId });

        foreach (var booking in bookings)
        {
            var eqQuery = @"
                SELECT be.EquipmentId as Id, e.Name, be.Quantity
                FROM BookingEquipment be
                JOIN Equipment e ON be.EquipmentId = e.Id
                WHERE be.BookingId = @BookingId";
            booking.Equipment = connection.Query<EquipmentItemResponse>(eqQuery, new { BookingId = booking.Id }).ToList();
        }

        return bookings;
    }
}
