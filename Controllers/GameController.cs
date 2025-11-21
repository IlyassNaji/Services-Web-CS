using CRUD1.Data;
using CRUD1.DTOs;
using CRUD1.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CRUD1.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GameController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public GameController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("Progression/{userId:int}")]
    public async Task<ActionResult<ProgressionDto>> GetProgression(int userId)
    {
        var progression = await GetProgressionEntity(userId);
        if (progression == null)
        {
            return BadRequest(NoProgression());
        }

        return Ok(ToDto(progression));
    }

    [HttpGet("Initialize/{userId:int}")]
    public async Task<ActionResult<ProgressionDto>> Initialize(int userId)
    {
        if (!await _context.Users.AnyAsync(u => u.Id == userId))
        {
            return NotFound(UserNotFound());
        }

        if (await _context.Progressions.AnyAsync(p => p.UserId == userId))
        {
            return BadRequest(new ErrorResponse("Progression already exists", "PROGRESSION_EXISTS"));
        }

        var progression = new Progression
        {
            UserId = userId,
            Count = 0,
            TotalClickValue = 0,
            Multiplier = 1,
            BestScore = 0
        };

        await _context.Progressions.AddAsync(progression);
        var saved = await _context.SaveChangesAsync();
        if (saved == 0)
        {
            return BadRequest(new ErrorResponse("Failed to initialize progression", "INITIALIZATION_FAILED"));
        }

        return Ok(ToDto(progression));
    }

    [HttpGet("Click/{userId:int}")]
    public async Task<ActionResult<ClickResponse>> Click(int userId)
    {
        var progression = await GetProgressionEntity(userId);
        if (progression == null)
        {
            return BadRequest(NoProgression());
        }

        var incrementBase = Math.Max(1, 1 + progression.TotalClickValue);
        var gainedClicks = progression.Multiplier * incrementBase;

        progression.Count += gainedClicks;
        progression.BestScore = Math.Max(progression.BestScore, progression.Count);
        await _context.SaveChangesAsync();

        return Ok(new ClickResponse(progression.Count, progression.Multiplier));
    }

    [HttpGet("ResetCost/{userId:int}")]
    public async Task<ActionResult<ResetCostResponse>> GetResetCost(int userId)
    {
        var progression = await GetProgressionEntity(userId);
        if (progression == null)
        {
            return BadRequest(NoProgression());
        }

        return Ok(new ResetCostResponse(CalculateResetCost(progression.Multiplier)));
    }

    [HttpPost("Reset/{userId:int}")]
    public async Task<ActionResult<ProgressionDto>> Reset(int userId)
    {
        var progression = await GetProgressionEntity(userId);
        if (progression == null)
        {
            return BadRequest(NoProgression());
        }

        var cost = CalculateResetCost(progression.Multiplier);
        if (progression.Count < cost)
        {
            return BadRequest(new ErrorResponse("Not enough clicks to reset", "INSUFFICIENT_CLICKS"));
        }

        progression.BestScore = Math.Max(progression.BestScore, progression.Count);
        progression.Count = 0;
        progression.TotalClickValue = 0;
        progression.Multiplier += 1;

        await _context.Inventories.Where(i => i.UserId == userId).ExecuteDeleteAsync();
        await _context.SaveChangesAsync();

        return Ok(ToDto(progression));
    }

    [HttpGet("BestScore")]
    public async Task<ActionResult<BestScoreResponse>> GetBestScore()
    {
        var best = await _context.Progressions.AsNoTracking()
            .OrderByDescending(p => p.BestScore)
            .FirstOrDefaultAsync();

        if (best == null)
        {
            return NotFound(new ErrorResponse("No progressions found", "NO_PROGRESSIONS"));
        }

        return Ok(new BestScoreResponse(best.UserId, best.BestScore));
    }

    private async Task<Progression?> GetProgressionEntity(int userId)
    {
        return await _context.Progressions.FirstOrDefaultAsync(p => p.UserId == userId);
    }

    private static ProgressionDto ToDto(Progression progression) => new(progression.UserId, progression.Count, progression.TotalClickValue, progression.Multiplier, progression.BestScore);

    private static ErrorResponse NoProgression() => new("User does not have a progression", "NO_PROGRESSION");

    private static ErrorResponse UserNotFound() => new("User not found", "USER_NOT_FOUND");

    private static int CalculateResetCost(int multiplier)
    {
        const double baseCost = 100.0;
        const double growthFactor = 1.5;
        var cost = baseCost * Math.Pow(growthFactor, multiplier - 1);
        return (int)Math.Floor(cost);
    }
}
