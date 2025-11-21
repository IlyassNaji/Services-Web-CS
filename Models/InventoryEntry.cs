using System.ComponentModel.DataAnnotations;

namespace CRUD1.Models;

public class InventoryEntry
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int UserId { get; set; }

    [Required]
    public int ItemId { get; set; }

    [Range(0, int.MaxValue)]
    public int Quantity { get; set; }

    public User User { get; set; } = null!;
    public Item Item { get; set; } = null!;
}
