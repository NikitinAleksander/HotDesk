using System.Data;
using Dapper;
using HotDesk.Server.Data;
using HotDesk.Server.DTOs;
using HotDesk.Server.Models;

namespace HotDesk.Server.Repositories;

public class DeskRepository : IDeskRepository
{
    private readonly DapperContext _context;

    public DeskRepository(DapperContext context)
    {
        _context = context;
    }

    public IEnumerable<DeskResponse> GetAll(DeskFilterRequest? filter = null)
    {
        using var connection = _context.CreateConnection();
        
        var dateStr = filter?.Date?.ToString("yyyy-MM-dd") ?? DateTime.Today.ToString("yyyy-MM-dd");
        
        var query = @"
            SELECT d.Id, d.RoomId, d.Number, d.HasMonitor, d.MonitorSize, d.MonitorCount, 
                   d.HasHeadphones, d.HasStandingDesk, d.Notes,
                   r.Name as RoomName,
                   b.Id as BuildingId, b.Name as BuildingName,
                   CASE WHEN bk.HasBooking = 1 THEN 1 ELSE 0 END AS IsBooked,
                   CASE WHEN bk.HasPartial = 1 THEN 1 ELSE 0 END AS IsBookedPartially,
                   bk.UserId AS BookedByUserId,
                   bk.UserName as BookedByUserName
            FROM Desks d
            JOIN Rooms r ON d.RoomId = r.Id
            JOIN Buildings b ON r.BuildingId = b.Id
            LEFT JOIN (
                SELECT 
                    DeskId,
                    MAX(UserId) as UserId,
                    MAX(UserName) as UserName,
                    CASE WHEN COUNT(*) > 0 THEN 1 ELSE 0 END as HasBooking,
                    CASE WHEN SUM(CASE WHEN IsAllDay = 0 THEN 1 ELSE 0 END) > 0 THEN 1 ELSE 0 END as HasPartial
                FROM Bookings b2
                LEFT JOIN Users u ON b2.UserId = u.Id
                WHERE b2.BookingDate = @Date AND b2.Status = 'Active'
                GROUP BY DeskId
            ) bk ON d.Id = bk.DeskId
            WHERE d.IsActive = 1";

        var parameters = new DynamicParameters();
        parameters.Add("Date", dateStr);

        if (filter?.RoomId.HasValue == true)
        {
            query += " AND d.RoomId = @RoomId";
            parameters.Add("RoomId", filter.RoomId.Value);
        }

        if (filter?.HasMonitor == true)
            query += " AND d.HasMonitor = 1";
        else if (filter?.HasMonitor == false)
            query += " AND d.HasMonitor = 0";

        if (!string.IsNullOrEmpty(filter?.MonitorSize))
        {
            query += " AND d.MonitorSize = @MonitorSize";
            parameters.Add("MonitorSize", filter.MonitorSize);
        }

        if (filter?.MonitorCount.HasValue == true)
        {
            query += " AND d.MonitorCount >= @MonitorCount";
            parameters.Add("MonitorCount", filter.MonitorCount.Value);
        }

        if (filter?.HasHeadphones == true)
            query += " AND d.HasHeadphones = 1";
        else if (filter?.HasHeadphones == false)
            query += " AND d.HasHeadphones = 0";

        if (filter?.HasStandingDesk == true)
            query += " AND d.HasStandingDesk = 1";
        else if (filter?.HasStandingDesk == false)
            query += " AND d.HasStandingDesk = 0";

        query += " ORDER BY d.Number";

        var desks = connection.Query<DeskResponse>(query, parameters).ToList();

        foreach (var desk in desks)
        {
            desk.AvailableSlots = GetAvailableSlots(connection, desk.Id, dateStr);
            desk.BookedSlots = GetBookedSlots(connection, desk.Id, dateStr);
        }

        return desks;
    }

    private List<TimeSlot> GetAvailableSlots(IDbConnection connection, int deskId, string date)
    {
        var bookedQuery = @"
            SELECT StartTime, EndTime, IsAllDay 
            FROM Bookings 
            WHERE DeskId = @DeskId AND BookingDate = @Date AND Status = 'Active'";
        
        var bookedSlots = connection.Query<(string StartTime, string EndTime, int IsAllDay)>(bookedQuery, 
            new { DeskId = deskId, Date = date }).ToList();

        if (bookedSlots.Any(b => b.IsAllDay == 1))
            return new List<TimeSlot>();

        var workStart = TimeSpan.FromHours(8);
        var workEnd = TimeSpan.FromHours(20);
        
        var now = DateTime.UtcNow;
        var localNow = now.ToLocalTime();
        var bookingDate = DateTime.Parse(date);
        var isToday = bookingDate.Date == localNow.Date;
        
        if (isToday)
        {
            var currentTime = new TimeSpan(localNow.Hour, localNow.Minute, 0);
            var minStartTime = currentTime.Add(TimeSpan.FromMinutes(30));
            
            var minutes = minStartTime.Minutes;
            var hours = minStartTime.Hours;
            
            if (minutes > 0 && minutes <= 30)
            {
                minStartTime = TimeSpan.FromHours(hours) + TimeSpan.FromMinutes(30);
            }
            else if (minutes > 30)
            {
                minStartTime = TimeSpan.FromHours(hours + 1);
            }
            
            if (minStartTime > workStart)
            {
                workStart = minStartTime;
            }
        }
        
        if (workStart >= workEnd)
            return new List<TimeSlot>();
        
        var available = new List<TimeSlot>();
        var current = workStart;

        foreach (var booked in bookedSlots.OrderBy(b => TimeSpan.Parse(b.StartTime)))
        {
            var bookedStart = TimeSpan.Parse(booked.StartTime);
            var bookedEnd = TimeSpan.Parse(booked.EndTime);

            if (current < bookedStart)
            {
                available.Add(new TimeSlot 
                { 
                    Start = FormatTime(current), 
                    End = FormatTime(bookedStart) 
                });
            }
            current = bookedEnd > current ? bookedEnd : current;
        }

        if (current < workEnd)
        {
            available.Add(new TimeSlot 
            { 
                Start = FormatTime(current), 
                End = FormatTime(workEnd) 
            });
        }

        return available;
    }

    private List<TimeSlot> GetBookedSlots(IDbConnection connection, int deskId, string date)
    {
        var query = @"
            SELECT StartTime, EndTime 
            FROM Bookings 
            WHERE DeskId = @DeskId AND BookingDate = @Date AND Status = 'Active'
            ORDER BY StartTime";
        
        return connection.Query<TimeSlot>(query, new { DeskId = deskId, Date = date }).ToList();
    }

    private string FormatTime(TimeSpan ts)
    {
        return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}";
    }

    public Desk? GetById(int id)
    {
        using var connection = _context.CreateConnection();
        var query = "SELECT * FROM Desks WHERE Id = @Id";
        return connection.QueryFirstOrDefault<Desk>(query, new { Id = id });
    }

    public Desk Create(Desk desk)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            INSERT INTO Desks (RoomId, Number, HasMonitor, MonitorSize, MonitorCount, HasHeadphones, HasStandingDesk, Notes)
            VALUES (@RoomId, @Number, @HasMonitor, @MonitorSize, @MonitorCount, @HasHeadphones, @HasStandingDesk, @Notes);
            SELECT last_insert_rowid();
        ";
        
        var id = connection.ExecuteScalar<int>(query, new
        {
            desk.RoomId,
            desk.Number,
            HasMonitor = desk.HasMonitor ? 1 : 0,
            desk.MonitorSize,
            desk.MonitorCount,
            HasHeadphones = desk.HasHeadphones ? 1 : 0,
            HasStandingDesk = desk.HasStandingDesk ? 1 : 0,
            desk.Notes
        });

        desk.Id = id;
        return desk;
    }

    public bool Update(int id, Desk desk)
    {
        using var connection = _context.CreateConnection();
        var query = @"
            UPDATE Desks SET 
                RoomId = @RoomId,
                Number = @Number, 
                HasMonitor = @HasMonitor, 
                MonitorSize = @MonitorSize, 
                MonitorCount = @MonitorCount, 
                HasHeadphones = @HasHeadphones, 
                HasStandingDesk = @HasStandingDesk, 
                Notes = @Notes
            WHERE Id = @Id
        ";
        
        var affected = connection.Execute(query, new
        {
            Id = id,
            desk.RoomId,
            desk.Number,
            HasMonitor = desk.HasMonitor ? 1 : 0,
            desk.MonitorSize,
            desk.MonitorCount,
            HasHeadphones = desk.HasHeadphones ? 1 : 0,
            HasStandingDesk = desk.HasStandingDesk ? 1 : 0,
            desk.Notes
        });

        return affected > 0;
    }

    public bool Delete(int id)
    {
        using var connection = _context.CreateConnection();
        
        connection.Execute("DELETE FROM Bookings WHERE DeskId = @Id", new { Id = id });
        var query = "UPDATE Desks SET IsActive = 0 WHERE Id = @Id";
        var affected = connection.Execute(query, new { Id = id });
        return affected > 0;
    }
}
