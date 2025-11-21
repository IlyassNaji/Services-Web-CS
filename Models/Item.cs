using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRUD1.Models;

public class Item
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int Price { get; set; }

    [Range(1, int.MaxValue)]
    public int MaxQuantity { get; set; } = 1;

    [Range(0, int.MaxValue)]
    public int ClickValue { get; set; }

    public ICollection<InventoryEntry> InventoryEntries { get; set; } = new List<InventoryEntry>();
}
