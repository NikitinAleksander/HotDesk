using HotDesk.Server.DTOs;
using HotDesk.Server.Models;
using HotDesk.Server.Repositories;
using HotDesk.Server.Data;
using Microsoft.Data.Sqlite;
using Dapper;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace HotDesk.Tests;

public class TimeSpanTypeHandler : SqlMapper.TypeHandler<TimeSpan>
{
    public override void SetValue(IDbDataParameter parameter, TimeSpan value)
    {
        parameter.Value = value.ToString(@"hh\:mm");
    }

    public override TimeSpan Parse(object value)
    {
        if (value is string s)
            return TimeSpan.Parse(s);
        return (TimeSpan)value;
    }
}

public class BuildingRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DapperContext _context;
    private readonly BuildingRepository _repository;
    private readonly string _dbPath;

    public BuildingRepositoryTests()
    {
        SqlMapper.AddTypeHandler(new TimeSpanTypeHandler());
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={_dbPath}";
        _connection = new SqliteConnection(connectionString);
        _connection.Open();
        
        var inMemorySettings = new Dictionary<string, string?> {
            {"ConnectionStrings:DefaultConnection", connectionString}
        };
        
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
        
        _context = new DapperContext(configuration);
        _repository = new BuildingRepository(_context);
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        _connection.Execute(@"
            CREATE TABLE Buildings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Address TEXT,
                PhotoUrl TEXT,
                WorkStart TEXT NOT NULL DEFAULT '08:00',
                WorkEnd TEXT NOT NULL DEFAULT '20:00',
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            
            CREATE TABLE Rooms (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Description TEXT,
                PhotoUrl TEXT,

                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE Desks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RoomId INTEGER NOT NULL,
                Number INTEGER NOT NULL,
                HasMonitor INTEGER NOT NULL DEFAULT 0,
                MonitorSize TEXT,
                MonitorCount INTEGER NOT NULL DEFAULT 0,
                HasHeadphones INTEGER NOT NULL DEFAULT 0,
                HasStandingDesk INTEGER NOT NULL DEFAULT 0,
                Notes TEXT,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (RoomId) REFERENCES Rooms(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE Equipment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Type TEXT NOT NULL,
                TotalQuantity INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL DEFAULT 'User',
                FullName TEXT NOT NULL,
                Email TEXT,
                IsBlocked INTEGER NOT NULL DEFAULT 0,
                Status TEXT DEFAULT 'Pending',
                RejectionReason TEXT,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            
            CREATE TABLE Bookings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                DeskId INTEGER NOT NULL,
                BookingDate TEXT NOT NULL,
                StartTime TEXT NOT NULL DEFAULT '08:00',
                EndTime TEXT NOT NULL DEFAULT '20:00',
                IsAllDay INTEGER NOT NULL DEFAULT 1,
                Status TEXT NOT NULL DEFAULT 'Active',
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                CancellationReason TEXT,
                FOREIGN KEY (UserId) REFERENCES Users(Id),
                FOREIGN KEY (DeskId) REFERENCES Desks(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE BookingEquipment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BookingId INTEGER NOT NULL,
                EquipmentId INTEGER NOT NULL,
                Quantity INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BookingId) REFERENCES Bookings(Id) ON DELETE CASCADE,
                FOREIGN KEY (EquipmentId) REFERENCES Equipment(Id) ON DELETE CASCADE
            );
        ");
        
        _connection.Execute(@"
            INSERT INTO Buildings (Name, Address, WorkStart, WorkEnd) VALUES 
            ('Test Building', 'Test Address', '08:00', '20:00'),
            ('Building 2', 'Address 2', '09:00', '21:00');
        ");
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
    }

    [Fact]
    public void GetAll_ReturnsBuildings()
    {
        var result = _repository.GetAll();
        
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public void GetById_ReturnsBuilding()
    {
        var result = _repository.GetById(1);
        
        Assert.NotNull(result);
        Assert.Equal("Test Building", result.Name);
    }

    [Fact]
    public void GetById_ReturnsNull_WhenNotFound()
    {
        var result = _repository.GetById(999);
        
        Assert.Null(result);
    }

    [Fact]
    public void Create_ReturnsCreatedBuilding()
    {
        var request = new BuildingRequest 
        { 
            Name = "New Building", 
            Address = "New Address",
            WorkStart = TimeSpan.FromHours(8),
            WorkEnd = TimeSpan.FromHours(18)
        };
        
        var result = _repository.Create(request);
        
        Assert.NotNull(result);
        Assert.Equal("New Building", result.Name);
        Assert.True(result.Id > 0);
    }

    [Fact]
    public void Update_ReturnsTrue_WhenSuccessful()
    {
        var request = new BuildingRequest 
        { 
            Name = "Updated Building", 
            Address = "Updated Address",
            WorkStart = TimeSpan.FromHours(8),
            WorkEnd = TimeSpan.FromHours(20)
        };
        
        var result = _repository.Update(1, request);
        
        Assert.True(result);
        var updated = _repository.GetById(1);
        Assert.Equal("Updated Building", updated.Name);
    }

    [Fact]
    public void Delete_ReturnsTrue_WhenSuccessful()
    {
        var result = _repository.Delete(2);
        
        Assert.True(result);
        var deleted = _repository.GetById(2);
        Assert.NotNull(deleted);
        Assert.False(deleted.IsActive);
    }
}

public class DeskRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DapperContext _context;
    private readonly DeskRepository _repository;
    private readonly string _dbPath;

    public DeskRepositoryTests()
    {
        SqlMapper.AddTypeHandler(new TimeSpanTypeHandler());
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={_dbPath}";
        _connection = new SqliteConnection(connectionString);
        _connection.Open();
        
        var inMemorySettings = new Dictionary<string, string?> {
            {"ConnectionStrings:DefaultConnection", connectionString}
        };
        
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
        
        _context = new DapperContext(configuration);
        _repository = new DeskRepository(_context);
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        _connection.Execute(@"
            CREATE TABLE Buildings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Address TEXT,
                PhotoUrl TEXT,
                WorkStart TEXT NOT NULL DEFAULT '08:00',
                WorkEnd TEXT NOT NULL DEFAULT '20:00',
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            
            CREATE TABLE Rooms (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Description TEXT,
                PhotoUrl TEXT,

                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE Desks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RoomId INTEGER NOT NULL,
                Number INTEGER NOT NULL,
                HasMonitor INTEGER NOT NULL DEFAULT 0,
                MonitorSize TEXT,
                MonitorCount INTEGER NOT NULL DEFAULT 0,
                HasHeadphones INTEGER NOT NULL DEFAULT 0,
                HasStandingDesk INTEGER NOT NULL DEFAULT 0,
                Notes TEXT,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (RoomId) REFERENCES Rooms(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE Equipment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Type TEXT NOT NULL,
                TotalQuantity INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL DEFAULT 'User',
                FullName TEXT NOT NULL,
                Email TEXT,
                IsBlocked INTEGER NOT NULL DEFAULT 0,
                Status TEXT DEFAULT 'Pending',
                RejectionReason TEXT,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            
            CREATE TABLE Bookings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                DeskId INTEGER NOT NULL,
                BookingDate TEXT NOT NULL,
                StartTime TEXT NOT NULL DEFAULT '08:00',
                EndTime TEXT NOT NULL DEFAULT '20:00',
                IsAllDay INTEGER NOT NULL DEFAULT 1,
                Status TEXT NOT NULL DEFAULT 'Active',
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                CancellationReason TEXT,
                FOREIGN KEY (UserId) REFERENCES Users(Id),
                FOREIGN KEY (DeskId) REFERENCES Desks(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE BookingEquipment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BookingId INTEGER NOT NULL,
                EquipmentId INTEGER NOT NULL,
                Quantity INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BookingId) REFERENCES Bookings(Id) ON DELETE CASCADE,
                FOREIGN KEY (EquipmentId) REFERENCES Equipment(Id) ON DELETE CASCADE
            );
        ");
        
        _connection.Execute(@"
            INSERT INTO Buildings (Name, Address, WorkStart, WorkEnd) VALUES 
            ('Test Building', 'Test Address', '08:00', '20:00');
            
            INSERT INTO Rooms (BuildingId, Name) VALUES 
            (1, 'Test Room');
            
            INSERT INTO Desks (RoomId, Number, HasMonitor, MonitorSize, MonitorCount, HasHeadphones, HasStandingDesk) VALUES 
            (1, 1, 1, '27', 2, 1, 1),
            (1, 2, 1, '24', 1, 0, 0),
            (1, 3, 0, '0', 0, 1, 0);
        ");
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
    }

    [Fact]
    public void GetAll_ReturnsDesks()
    {
        var filter = new DeskFilterRequest { RoomId = 1 };
        
        var result = _repository.GetAll(filter).ToList();
        
        Assert.NotNull(result);
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void GetAll_FiltersByRoomId()
    {
        _connection.Execute("INSERT INTO Rooms (BuildingId, Name) VALUES (1, 'Room 2')");
        _connection.Execute("INSERT INTO Desks (RoomId, Number) VALUES (2, 1)");
        
        var filter = new DeskFilterRequest { RoomId = 2 };
        
        var result = _repository.GetAll(filter).ToList();
        
        Assert.Single(result);
        Assert.Equal(1, result[0].Number);
    }

    [Fact]
    public void GetAll_FiltersByHasMonitor()
    {
        var filter = new DeskFilterRequest { RoomId = 1, HasMonitor = true };
        
        var result = _repository.GetAll(filter).ToList();
        
        Assert.Equal(2, result.Count);
        Assert.True(result.All(d => d.HasMonitor));
    }

    [Fact]
    public void GetAll_FiltersByHasHeadphones()
    {
        var filter = new DeskFilterRequest { RoomId = 1, HasHeadphones = true };
        
        var result = _repository.GetAll(filter).ToList();
        
        Assert.Equal(2, result.Count);
        Assert.True(result.All(d => d.HasHeadphones));
    }

    [Fact]
    public void GetAll_FiltersByHasStandingDesk()
    {
        var filter = new DeskFilterRequest { RoomId = 1, HasStandingDesk = true };
        
        var result = _repository.GetAll(filter).ToList();
        
        Assert.Single(result);
        Assert.True(result[0].HasStandingDesk);
    }

    [Fact]
    public void GetAll_ReturnsAvailableSlots()
    {
        var filter = new DeskFilterRequest { RoomId = 1, Date = DateTime.Today };
        
        var result = _repository.GetAll(filter).ToList();
        
        Assert.NotNull(result[0].AvailableSlots);
        Assert.NotEmpty(result[0].AvailableSlots);
    }

    [Fact]
    public void GetById_ReturnsDesk()
    {
        var result = _repository.GetById(1);
        
        Assert.NotNull(result);
        Assert.Equal(1, result.Number);
    }

    [Fact]
    public void GetById_ReturnsNull_WhenNotFound()
    {
        var result = _repository.GetById(999);
        
        Assert.Null(result);
    }

    [Fact]
    public void Create_ReturnsCreatedDesk()
    {
        var desk = new Desk 
        { 
            RoomId = 1, 
            Number = 4,
            HasMonitor = true,
            MonitorSize = "24",
            MonitorCount = 1
        };
        
        var result = _repository.Create(desk);
        
        Assert.NotNull(result);
        Assert.Equal(4, result.Number);
        Assert.True(result.Id > 0);
    }

    [Fact]
    public void Update_ReturnsTrue_WhenSuccessful()
    {
        var desk = new Desk 
        { 
            Id = 1,
            RoomId = 1, 
            Number = 10,
            HasMonitor = true,
            MonitorSize = "32",
            MonitorCount = 2
        };
        
        var result = _repository.Update(1, desk);
        
        Assert.True(result);
        var updated = _repository.GetById(1);
        Assert.Equal(10, updated.Number);
    }

    [Fact]
    public void Delete_ReturnsTrue_WhenSuccessful()
    {
        var result = _repository.Delete(3);
        
        Assert.True(result);
        var deleted = _repository.GetById(3);
        Assert.NotNull(deleted);
        Assert.False(deleted.IsActive);
    }
}

public class BookingRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DapperContext _context;
    private readonly BookingRepository _repository;
    private readonly string _dbPath;

    public BookingRepositoryTests()
    {
        SqlMapper.AddTypeHandler(new TimeSpanTypeHandler());
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={_dbPath}";
        _connection = new SqliteConnection(connectionString);
        _connection.Open();
        
        var inMemorySettings = new Dictionary<string, string?> {
            {"ConnectionStrings:DefaultConnection", connectionString}
        };
        
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
        
        _context = new DapperContext(configuration);
        _repository = new BookingRepository(_context);
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        _connection.Execute(@"
            CREATE TABLE Buildings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Address TEXT,
                PhotoUrl TEXT,
                WorkStart TEXT NOT NULL DEFAULT '08:00',
                WorkEnd TEXT NOT NULL DEFAULT '20:00',
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            
            CREATE TABLE Rooms (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Description TEXT,
                PhotoUrl TEXT,

                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE Desks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RoomId INTEGER NOT NULL,
                Number INTEGER NOT NULL,
                HasMonitor INTEGER NOT NULL DEFAULT 0,
                MonitorSize TEXT,
                MonitorCount INTEGER NOT NULL DEFAULT 0,
                HasHeadphones INTEGER NOT NULL DEFAULT 0,
                HasStandingDesk INTEGER NOT NULL DEFAULT 0,
                Notes TEXT,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (RoomId) REFERENCES Rooms(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE Equipment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Type TEXT NOT NULL,
                TotalQuantity INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL DEFAULT 'User',
                FullName TEXT NOT NULL,
                Email TEXT,
                IsBlocked INTEGER NOT NULL DEFAULT 0,
                Status TEXT DEFAULT 'Pending',
                RejectionReason TEXT,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            
            CREATE TABLE Bookings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                DeskId INTEGER NOT NULL,
                BookingDate TEXT NOT NULL,
                StartTime TEXT NOT NULL DEFAULT '08:00',
                EndTime TEXT NOT NULL DEFAULT '20:00',
                IsAllDay INTEGER NOT NULL DEFAULT 1,
                Status TEXT NOT NULL DEFAULT 'Active',
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                CancellationReason TEXT,
                FOREIGN KEY (UserId) REFERENCES Users(Id),
                FOREIGN KEY (DeskId) REFERENCES Desks(Id) ON DELETE CASCADE
            );
            
            CREATE TABLE BookingEquipment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BookingId INTEGER NOT NULL,
                EquipmentId INTEGER NOT NULL,
                Quantity INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BookingId) REFERENCES Bookings(Id) ON DELETE CASCADE,
                FOREIGN KEY (EquipmentId) REFERENCES Equipment(Id) ON DELETE CASCADE
            );
        ");
        
        _connection.Execute(@"
            INSERT INTO Buildings (Name, Address, WorkStart, WorkEnd) VALUES 
            ('Test Building', 'Test Address', '08:00', '20:00');
            
            INSERT INTO Rooms (BuildingId, Name) VALUES 
            (1, 'Test Room');
            
            INSERT INTO Desks (RoomId, Number) VALUES 
            (1, 1), (1, 2);
            
            INSERT INTO Users (Username, PasswordHash, Role, FullName) VALUES 
            ('testuser', 'hash', 'User', 'Test User'),
            ('admin', 'hash', 'Admin', 'Admin User');
            
            INSERT INTO Bookings (UserId, DeskId, BookingDate, StartTime, EndTime, IsAllDay, Status) VALUES 
            (1, 1, @Date, '08:00', '20:00', 1, 'Active'),
            (1, 2, @Date, '10:00', '14:00', 0, 'Active');
        ", new { Date = DateTime.Today.ToString("yyyy-MM-dd") });
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
    }

    [Fact]
    public void GetAllBookings_ReturnsBookings()
    {
        var result = _repository.GetAllBookings();
        
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public void GetUserBookings_ReturnsUserBookings()
    {
        var result = _repository.GetUserBookings(1);
        
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public void GetById_ReturnsBooking()
    {
        var result = _repository.GetById(1);
        
        Assert.NotNull(result);
        Assert.Equal(1, result.DeskId);
    }

    [Fact]
    public void Create_ReturnsCreatedBooking()
    {
        var request = new BookingRequest 
        { 
            DeskId = 2,
            BookingDate = DateTime.Today.AddDays(1),
            StartTime = "09:00",
            EndTime = "17:00",
            IsAllDay = false
        };
        
        var result = _repository.Create(1, request);
        
        Assert.NotNull(result);
        Assert.True(result.Id > 0);
    }

    [Fact]
    public void HasOverlappingBooking_ReturnsTrue_WhenOverlap()
    {
        var result = _repository.HasOverlappingBooking(1, DateTime.Today, "09:00", "15:00");
        
        Assert.True(result);
    }

    [Fact]
    public void HasOverlappingBooking_ReturnsFalse_WhenNoOverlap()
    {
        var result = _repository.HasOverlappingBooking(1, DateTime.Today, "21:00", "23:00");
        
        Assert.False(result);
    }

    [Fact]
    public void Cancel_ReturnsTrue_WhenSuccessful()
    {
        var result = _repository.Cancel(1, 1);
        
        Assert.True(result);
        var cancelled = _repository.GetById(1);
        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public void CancelByAdmin_ReturnsTrue_WhenSuccessful()
    {
        var result = _repository.CancelByAdmin(2, "Admin cancelled");
        
        Assert.True(result);
        var cancelled = _repository.GetById(2);
        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public void GetActiveBooking_ReturnsBooking_WhenDeskBooked()
    {
        var result = _repository.GetActiveBooking(1, DateTime.Today, "09:00", "17:00");
        
        Assert.NotNull(result);
    }

    [Fact]
    public void GetActiveBooking_ReturnsNull_WhenDeskNotBooked()
    {
        var result = _repository.GetActiveBooking(999, DateTime.Today.AddDays(1), "09:00", "17:00");
        
        Assert.Null(result);
    }
}

public class UserRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DapperContext _context;
    private readonly UserRepository _repository;
    private readonly string _dbPath;

    public UserRepositoryTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={_dbPath}";
        _connection = new SqliteConnection(connectionString);
        _connection.Open();
        
        var inMemorySettings = new Dictionary<string, string?> {
            {"ConnectionStrings:DefaultConnection", connectionString}
        };
        
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
        
        _context = new DapperContext(configuration);
        _repository = new UserRepository(_context);
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        _connection.Execute(@"
            CREATE TABLE Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL DEFAULT 'User',
                FullName TEXT NOT NULL,
                Email TEXT,
                IsBlocked INTEGER NOT NULL DEFAULT 0,
                Status TEXT DEFAULT 'Pending',
                RejectionReason TEXT,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            
            CREATE TABLE Bookings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                DeskId INTEGER NOT NULL,
                BookingDate TEXT NOT NULL,
                StartTime TEXT NOT NULL DEFAULT '08:00',
                EndTime TEXT NOT NULL DEFAULT '20:00',
                IsAllDay INTEGER NOT NULL DEFAULT 1,
                Status TEXT NOT NULL DEFAULT 'Active',
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                CancellationReason TEXT,
                FOREIGN KEY (UserId) REFERENCES Users(Id)
            );
        ");
        
        _connection.Execute(@"
            INSERT INTO Users (Username, PasswordHash, Role, FullName, IsBlocked, Status) VALUES 
            ('testuser', 'hash', 'User', 'Test User', 0, 'Approved'),
            ('admin', 'hash', 'Admin', 'Admin User', 0, 'Approved'),
            ('blocked', 'hash', 'User', 'Blocked User', 1, 'Approved'),
            ('pending', 'hash', 'User', 'Pending User', 0, 'Pending');
        ");
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
    }

    [Fact]
    public void GetAll_ReturnsUsers()
    {
        var result = _repository.GetAll();
        
        Assert.NotNull(result);
        Assert.Equal(4, result.Count());
    }

    [Fact]
    public void GetById_ReturnsUser()
    {
        var result = _repository.GetById(1);
        
        Assert.NotNull(result);
        Assert.Equal("testuser", result.Username);
    }

    [Fact]
    public void GetByUsername_ReturnsUser()
    {
        var result = _repository.GetByUsername("testuser");
        
        Assert.NotNull(result);
        Assert.Equal("Test User", result.FullName);
    }

    [Fact]
    public void GetByUsername_ReturnsNull_WhenNotFound()
    {
        var result = _repository.GetByUsername("nonexistent");
        
        Assert.Null(result);
    }

    [Fact]
    public void Create_ReturnsCreatedUser_WithPendingStatus()
    {
        var request = new RegisterRequest 
        { 
            Username = "newuser", 
            Password = "password123", 
            FullName = "New User",
            Email = "new@test.com"
        };
        
        var result = _repository.Create(request);
        
        Assert.NotNull(result);
        Assert.Equal("newuser", result.Username);
        Assert.Equal(RegistrationStatus.Pending, result.Status);
    }

    [Fact]
    public void Update_ReturnsTrue_WhenSuccessful()
    {
        var request = new UpdateUserRequest 
        { 
            FullName = "Updated Name",
            Email = "updated@test.com"
        };
        
        var result = _repository.Update(1, request);
        
        Assert.True(result);
        var updated = _repository.GetById(1);
        Assert.Equal("Updated Name", updated.FullName);
    }

    [Fact]
    public void Delete_ReturnsTrue_WhenSuccessful()
    {
        var result = _repository.Delete(1);
        
        Assert.True(result);
        var user = _repository.GetById(1);
        Assert.Null(user);
    }

    [Fact]
    public void ApproveUser_ReturnsTrue_WhenSuccessful()
    {
        var result = _repository.ApproveUser(4);
        
        Assert.True(result);
        var user = _repository.GetById(4);
        Assert.Equal(RegistrationStatus.Approved, user.Status);
    }

    [Fact]
    public void RejectUser_ReturnsTrue_WithReason()
    {
        var result = _repository.RejectUser(4, "Invalid info");
        
        Assert.True(result);
        var user = _repository.GetById(4);
        Assert.Equal(RegistrationStatus.Rejected, user.Status);
        Assert.Equal("Invalid info", user.RejectionReason);
    }

    [Fact]
    public void GetPendingUsers_ReturnsOnlyPendingUsers()
    {
        var result = _repository.GetPendingUsers();
        
        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("pending", result.First().Username);
    }
}
