using Azure.Core;
using ClinicDemo.Api.DTOs;
using ClinicDemo.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ClinicDemo.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly ClinicContext _db;
        private readonly IConfiguration _config;

        public AuthController(ClinicContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Username and password are required." });

            var doctor = await _db.Doctors.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Username == request.Username);

            if (doctor is null || !BCrypt.Net.BCrypt.Verify(request.Password, doctor.PasswordHash))
                return Unauthorized(new { message = "Invalid username or password." });

            return Ok(new { token = CreateToken(doctor), doctor.FullName });
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password) || string.IsNullOrWhiteSpace(request.FullName))
                return BadRequest(new { message = "Username, password and full name are required." });

            if (request.Password.Length < 6)
                return BadRequest(new { message = "Password must be at least 6 characters." });

            var username = request.Username.Trim();

            var usernameTaken = await _db.Doctors.AsNoTracking()
                .AnyAsync(d => d.Username == username);

            if (usernameTaken)
                return Conflict(new { message = "This username is already taken." });

            var doctor = new Doctor
            {
                Username = username,
                FullName = request.FullName.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
            };

            _db.Doctors.Add(doctor);
            await _db.SaveChangesAsync();

            return Ok(new { token = CreateToken(doctor), doctor.FullName });
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var doctorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var doctor = await _db.Doctors.AsNoTracking()
                .Where(d => d.Id == doctorId)
                .Select(d => new { d.Id, d.Username, d.FullName })
                .FirstOrDefaultAsync();

            if (doctor is null)
                return NotFound(new { message = "Doctor not found." });

            return Ok(doctor);
        }

        private string CreateToken(Doctor doctor)
        {
            var jwt = _config.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
            new Claim(ClaimTypes.NameIdentifier, doctor.Id.ToString()),
            new Claim(ClaimTypes.Name, doctor.FullName),
            new Claim("username", doctor.Username)
        };

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(int.Parse(jwt["ExpiryMinutes"]!)),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
