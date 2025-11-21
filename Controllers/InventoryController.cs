using CRUD1.Data;
using CRUD1.DTOs;
using CRUD1.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace CRUD1.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private const string ItemsSourceUrl = "https://csharp.nouvet.fr/front4/items.json";

    private readonly ApplicationDbContext _context;
    private readonly IHttpClientFactory _httpClientFactory;

    public InventoryController(ApplicationDbContext context, IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
    }

    [HttpGet("Seed")]
    public async Task<ActionResult<bool>> Seed()
    {
        try
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            await _context.Inventories.ExecuteDeleteAsync();
            await _context.Items.ExecuteDeleteAsync();

            var client = _httpClientFactory.CreateClient();
            using var response = await client.GetAsync(ItemsSourceUrl);
            response.EnsureSuccessStatusCode();

            var payload = await response.Content.ReadAsStringAsync();
            var seedItems = JsonSerializer.Deserialize<List<SeedItem>>(payload, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<SeedItem>();

            var entities = seedItems.Select(i => new Item
            {
                Name = i.Name,
                Price = i.Price,
                MaxQuantity = Math.Max(1, i.MaxQuantity),
                ClickValue = i.ClickValue
            }).ToList();

            await _context.Items.AddRangeAsync(entities);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(true);
        }
        catch (Exception)
        {
            return BadRequest(new ErrorResponse("Failed to seed inventory", "SEED_FAILED"));
        }
    }

    [HttpGet("Items")]
    public async Task<ActionResult<IEnumerable<ItemDto>>> GetItems()
    {
        var items = await _context.Items.AsNoTracking().ToListAsync();
        if (items.Count == 0)
        {
            return NotFound(new ErrorResponse("No items found", "NO_ITEMS"));
        }

        return Ok(items.Select(ToDto));
    }

    [HttpGet("UserInventory/{userId:int}")]
    public async Task<ActionResult<IEnumerable<InventoryEntryDto>>> GetUserInventory(int userId)
    {
        if (!await _context.Users.AnyAsync(u => u.Id == userId))
        {
            return NotFound(UserNotFound());
        }

        var entries = await _context.Inventories
            .AsNoTracking()
            .Include(i => i.Item)
            .Where(i => i.UserId == userId)
            .ToListAsync();

        return Ok(entries.Select(ToDto));
    }

    [HttpPost("Buy/{userId:int}/{itemId:int}")]
    public async Task<ActionResult<IEnumerable<InventoryEntryDto>>> Buy(int userId, int itemId)
    {
        var user = await _context.Users.Include(u => u.Progression).FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return NotFound(UserNotFound());
        }

        var progression = user.Progression;
        if (progression == null)
        {
            return BadRequest(NoProgression());
        }

        var item = await _context.Items.FirstOrDefaultAsync(i => i.Id == itemId);
        if (item == null)
        {
            return BadRequest(new ErrorResponse("Item not found", "ITEM_NOT_FOUND"));
        }

        if (progression.Count < item.Price)
        {
            return BadRequest(new ErrorResponse("Not enough money to buy the item", "NOT_ENOUGH_MONEY"));
        }

        var entry = await _context.Inventories.FirstOrDefaultAsync(i => i.UserId == userId && i.ItemId == itemId);
        if (entry == null)
        {
            entry = new InventoryEntry
            {
                UserId = userId,
                ItemId = itemId,
                Quantity = 0
            };

            await _context.Inventories.AddAsync(entry);
        }

        if (entry.Quantity >= item.MaxQuantity)
        {
            return BadRequest(new ErrorResponse("Inventory is full for this item", "INVENTORY_FULL"));
        }

        entry.Quantity += 1;
        progression.Count -= item.Price;
        progression.TotalClickValue += item.ClickValue;

        await _context.SaveChangesAsync();

        return await GetUserInventory(userId);
    }

    private static ItemDto ToDto(Item item) => new(item.Id, item.Name, item.Price, item.MaxQuantity, item.ClickValue);

    private static InventoryEntryDto ToDto(InventoryEntry entry) => new(
        entry.Id,
        entry.UserId,
        entry.ItemId,
        entry.Item.Name,
        entry.Quantity,
        entry.Item.ClickValue,
        entry.Item.Price,
        entry.Item.MaxQuantity);

    private static ErrorResponse UserNotFound() => new("User not found", "USER_NOT_FOUND");

    private static ErrorResponse NoProgression() => new("User does not have a progression", "NO_PROGRESSION");

    private sealed record SeedItem(string Name, int Price, int MaxQuantity, int ClickValue);
}
