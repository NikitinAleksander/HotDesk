using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HotDesk.Server.DTOs;
using HotDesk.Server.Models;
using HotDesk.Server.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace HotDesk.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;

    public AuthController(IUserRepository userRepository, IConfiguration configuration)
    {
        _userRepository = userRepository;
        _configuration = configuration;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        var user = _userRepository.GetByUsername(request.Username);
        
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Неверное имя пользователя или пароль" });
        }

        if (user.IsBlocked)
        {
            return Unauthorized(new { message = "Ваш аккаунт заблокирован. Обратитесь к администратору." });
        }

        if (user.Role != "Admin")
        {
            if (user.Status == RegistrationStatus.Pending)
            {
                return Unauthorized(new { message = "pending", reason = "Ваш аккаунт ожидает подтверждения администратора." });
            }
            if (user.Status == RegistrationStatus.Rejected)
            {
                return Unauthorized(new { message = "rejected", reason = user.RejectionReason ?? "Ваша регистрация была отклонена." });
            }
        }

        var token = GenerateJwtToken(user.Username, user.Role, user.Id);
        
        return Ok(new LoginResponse
        {
            Token = token,
            Username = user.Username,
            Role = user.Role,
            FullName = user.FullName
        });
    }

    [HttpPost("register")]
    public IActionResult Register([FromBody] RegisterRequest request)
    {
        if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
        {
            return BadRequest(new { message = "Имя пользователя и пароль обязательны" });
        }

        var existingUser = _userRepository.GetByUsername(request.Username);
        if (existingUser != null)
        {
            return BadRequest(new { message = "Пользователь с таким именем уже существует" });
        }

        try
        {
            var user = _userRepository.Create(request);

            if (user.Status == RegistrationStatus.Pending)
            {
                return Ok(new { message = "Регистрация успешна! Ваш аккаунт ожидает подтверждения администратора.", reason = "pending" });
            }
            else if (user.Status == RegistrationStatus.Rejected)
            {
                return Ok(new { message = "Ваша регистрация была отклонена.", reason = "rejected" });
            }

            return Ok(new { message = "Регистрация успешна!", reason = (string?)null });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Ошибка при регистрации: " + ex.Message });
        }
    }

    private string GenerateJwtToken(string username, string role, int userId)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? "DefaultSecretKey12345678901234567890"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"] ?? "HotDesk",
            audience: _configuration["Jwt:Audience"] ?? "HotDeskUsers",
            claims: claims,
            expires: DateTime.Now.AddHours(24),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
