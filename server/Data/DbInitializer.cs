using Dapper;
using HotDesk.Server.Models;

namespace HotDesk.Server.Data;

public class DbInitializer
{
    private readonly DapperContext _context;

    public DbInitializer(DapperContext context)
    {
        _context = context;
    }

    public void Initialize()
    {
        using var connection = _context.CreateConnection();
        connection.Open();

        var createTablesQuery = @"
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL DEFAULT 'User',
                FullName TEXT NOT NULL DEFAULT '',
                Email TEXT NOT NULL DEFAULT '',
                IsBlocked INTEGER NOT NULL DEFAULT 0,
                Status TEXT NOT NULL DEFAULT 'Pending',
                RejectionReason TEXT,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS Buildings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Address TEXT NOT NULL DEFAULT '',
                PhotoUrl TEXT NOT NULL DEFAULT '',
                WorkStart TEXT NOT NULL DEFAULT '08:00',
                WorkEnd TEXT NOT NULL DEFAULT '20:00',
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS BuildingAdmins (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                UserId INTEGER NOT NULL,
                FOREIGN KEY (BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE,
                FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
                UNIQUE(BuildingId, UserId)
            );

            CREATE TABLE IF NOT EXISTS Rooms (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Description TEXT NOT NULL DEFAULT '',
                PhotoUrl TEXT NOT NULL DEFAULT '',
                Capacity INTEGER NOT NULL DEFAULT 10,
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                FOREIGN KEY (BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS Desks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RoomId INTEGER NOT NULL,
                Number INTEGER NOT NULL,
                HasMonitor INTEGER NOT NULL DEFAULT 1,
                MonitorSize TEXT NOT NULL DEFAULT '24',
                MonitorCount INTEGER NOT NULL DEFAULT 1,
                HasHeadphones INTEGER NOT NULL DEFAULT 0,
                HasStandingDesk INTEGER NOT NULL DEFAULT 0,
                Notes TEXT,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (RoomId) REFERENCES Rooms(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS Equipment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Type TEXT NOT NULL DEFAULT 'Other',
                TotalQuantity INTEGER NOT NULL DEFAULT 1,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS Bookings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                DeskId INTEGER NOT NULL,
                BookingDate TEXT NOT NULL,
                StartTime TEXT NOT NULL DEFAULT '08:00',
                EndTime TEXT NOT NULL DEFAULT '20:00',
                IsAllDay INTEGER NOT NULL DEFAULT 1,
                Status TEXT NOT NULL DEFAULT 'Active',
                CancellationReason TEXT,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                FOREIGN KEY (UserId) REFERENCES Users(Id),
                FOREIGN KEY (DeskId) REFERENCES Desks(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS BookingEquipment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BookingId INTEGER NOT NULL,
                EquipmentId INTEGER NOT NULL,
                Quantity INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BookingId) REFERENCES Bookings(Id) ON DELETE CASCADE,
                FOREIGN KEY (EquipmentId) REFERENCES Equipment(Id) ON DELETE CASCADE
            );

            PRAGMA foreign_keys = ON;
        ";

        connection.Execute(createTablesQuery);

        var userCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM Users");
        if (userCount == 0)
        {
            var insertSeedData = @"
                INSERT INTO Users (Username, PasswordHash, Role, FullName, Email, Status) VALUES 
                ('admin', @AdminPassword, 'Admin', 'Главный Администратор', 'admin@hotdesk.local', 'Approved'),
                ('user', @UserPassword, 'User', 'Тестовый Пользователь', 'user@hotdesk.local', 'Approved');

                INSERT INTO Buildings (Name, Address, PhotoUrl, WorkStart, WorkEnd) VALUES 
                ('Коворкинг Центр', 'ул. Ленина, 1', 'https://images.unsplash.com/photo-1497366216548-37526070297c?w=800&auto=format&fit=crop', '08:00', '20:00'),
                ('Коворкинг Север', 'пр. Мира, 15', 'https://images.unsplash.com/photo-1527192491265-7e15c55b1ed2?w=800&auto=format&fit=crop', '09:00', '21:00'),
                ('Коворкинг Юг', 'ул. Победы, 25', 'https://images.unsplash.com/photo-1497366811353-6870744d04b2?w=800&auto=format&fit=crop', '08:00', '22:00');

                INSERT INTO BuildingAdmins (BuildingId, UserId) VALUES 
                (1, 1), (2, 1), (3, 1);

                INSERT INTO Rooms (BuildingId, Name, Description, PhotoUrl) VALUES 
                (1, 'Main Hall', 'Основной зал с 8 рабочими местами', 'https://images.unsplash.com/photo-1524758631624-e2822e304c36?w=800&auto=format&fit=crop'),
                (1, 'Quiet Zone', 'Тихая зона для концентрированной работы', 'https://images.unsplash.com/photo-1497366811353-6870744d04b2?w=800&auto=format&fit=crop'),
                (2, 'Open Space', 'Открытое пространство', 'https://images.unsplash.com/photo-1504384308090-c894fdcc538d?w=800&auto=format&fit=crop'),
                (3, 'Зал переговоров', 'Комната для совещаний', 'https://images.unsplash.com/photo-1431540015161-0bf868a2d407?w=800&auto=format&fit=crop');

                INSERT INTO Desks (RoomId, Number, HasMonitor, MonitorSize, MonitorCount, HasHeadphones, HasStandingDesk, Notes) VALUES 
                (1, 1, 1, '27', 2, 1, 1, 'У окна'),
                (1, 2, 1, '24', 1, 0, 0, NULL),
                (1, 3, 1, '32', 2, 1, 1, 'Тихая зона'),
                (1, 4, 0, '0', 0, 1, 0, 'Без монитора'),
                (1, 5, 1, '24', 1, 1, 0, NULL),
                (2, 1, 1, '27', 1, 0, 1, 'Стоячий стол'),
                (2, 2, 1, '24', 1, 0, 0, NULL),
                (2, 3, 1, '24', 2, 1, 0, 'Два монитора'),
                (3, 1, 1, '24', 1, 1, 0, NULL),
                (3, 2, 1, '27', 2, 1, 1, 'VIP место'),
                (4, 1, 1, '32', 2, 1, 0, 'Переговорная'),
                (4, 2, 1, '24', 1, 1, 0, NULL);

                INSERT INTO Equipment (BuildingId, Name, Type, TotalQuantity) VALUES 
                (1, 'Ноутбук MacBook Pro', 'Laptop', 3),
                (1, 'Монитор 27', 'Monitor', 2),
                (1, 'Наушники Sony', 'Headphones', 5),
                (2, 'Ноутбук Dell', 'Laptop', 2),
                (2, 'Монитор 24', 'Monitor', 4),
                (3, 'Проектор', 'Other', 1);

                INSERT INTO Bookings (UserId, DeskId, BookingDate, StartTime, EndTime, IsAllDay, Status) VALUES 
                (2, 1, '2026-02-20', '08:00', '20:00', 1, 'Completed'),
                (2, 3, '2026-02-25', '09:00', '17:00', 0, 'Completed'),
                (2, 5, '2026-03-01', '08:00', '20:00', 1, 'Cancelled'),
                (2, 2, '2026-03-03', '10:00', '14:00', 0, 'Active');
            ";

            connection.Execute(insertSeedData, new
            {
                AdminPassword = BCrypt.Net.BCrypt.HashPassword("admin123"),
                UserPassword = BCrypt.Net.BCrypt.HashPassword("user123")
            });
        }
    }
}
