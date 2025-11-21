using CRUD1.Data;
using CRUD1.DTOs;
using CRUD1.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CRUD1.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public UserController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserPublic>> GetById(int id)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound(UserNotFound());
        }

        return Ok(ToPublic(user));
    }

    [HttpPost("Login")]
    public async Task<ActionResult<UserPublic>> Login([FromBody] UserPass credentials)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == credentials.Username);
        if (user == null)
        {
            return NotFound(UserNotFound());
        }

        if (!string.Equals(user.Password, credentials.Password, StringComparison.Ordinal))
        {
            return Unauthorized(new ErrorResponse("Invalid password", "INVALID_PASSWORD"));
        }

        return Ok(ToPublic(user));
    }

    [HttpPost("Register")]
    public async Task<ActionResult<UserPublic>> Register([FromBody] UserPass request)
    {
        if (await _context.Users.AnyAsync(u => u.Username == request.Username))
        {
            return BadRequest(new ErrorResponse("Username already exists", "USERNAME_EXISTS"));
        }

        var role = await _context.Users.AnyAsync(u => u.Role == UserRole.Admin)
            ? UserRole.User
            : UserRole.Admin;

        var user = new User
        {
            Username = request.Username,
            Password = request.Password,
            Role = role
        };

        await _context.Users.AddAsync(user);
        var saved = await _context.SaveChangesAsync();
        if (saved == 0)
        {
            return BadRequest(new ErrorResponse("Registration failed", "REGISTRATION_FAILED"));
        }

        return CreatedAtAction(nameof(GetById), new { id = user.Id }, ToPublic(user));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<User>> Update(int id, [FromBody] UserUpdate request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound(UserNotFound());
        }

        if (!string.Equals(user.Username, request.Username, StringComparison.Ordinal) &&
            await _context.Users.AnyAsync(u => u.Username == request.Username))
        {
            return BadRequest(new ErrorResponse("Username already exists", "USERNAME_EXISTS"));
        }

        user.Username = request.Username;
        user.Password = request.Password;
        user.Role = request.Role == 0 ? UserRole.Admin : UserRole.User;

        await _context.SaveChangesAsync();
        return Ok(user);
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<bool>> Delete(int id)
    {
        var user = await _context.Users.Include(u => u.Progression).FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound(UserNotFound());
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return Ok(true);
    }

    [HttpGet("All")]
    public async Task<ActionResult<IEnumerable<UserPublic>>> GetAll()
    {
        var users = await _context.Users.AsNoTracking().ToListAsync();
        return Ok(users.Select(ToPublic));
    }

    [HttpGet("AllAdmin")]
    public async Task<ActionResult<IEnumerable<UserPublic>>> GetAllAdmin()
    {
        var admins = await _context.Users.AsNoTracking().Where(u => u.Role == UserRole.Admin).ToListAsync();
        return Ok(admins.Select(ToPublic));
    }

    [HttpGet("Search/{name}")]
    public async Task<ActionResult<IEnumerable<UserPublic>>> Search(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Ok(Enumerable.Empty<UserPublic>());
        }

        var matches = await _context.Users.AsNoTracking()
            .Where(u => EF.Functions.Like(u.Username, $"%{name}%"))
            .ToListAsync();

        return Ok(matches.Select(ToPublic));
    }

    private static UserPublic ToPublic(User user) => new(user.Id, user.Username, (int)user.Role);

    private static ErrorResponse UserNotFound() => new("User not found", "USER_NOT_FOUND");
}
